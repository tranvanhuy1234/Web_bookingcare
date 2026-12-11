using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.IntegrationTests.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Tests.IntegrationTests.Repositories;

[Collection("SqlServer")]
public sealed class ChatAuditRepositoryTests(SqlServerFixture fixture) : RepositoryTestBase(fixture)
{
    [SqlServerFact]
    public async Task ConversationQueriesDistinguishMembershipArchivedAndLeftState()
    {
        var repository = new ConversationRepository(Db);
        Assert.Equal(Data.ConversationId, (await repository.GetByAppointmentIdAsync(Data.AppointmentId))!.Id);
        Assert.True(await repository.IsMemberAsync(Data.ConversationId, Data.UserId));
        Assert.False(await repository.IsMemberAsync(Data.ConversationId, Data.OutsiderId));
        await repository.AddMemberAsync(new ConversationMember
        {
            ConversationId = Data.ConversationId, UserId = Data.OutsiderId, JoinedAt = DateTime.UtcNow
        });
        Assert.False(await repository.IsMemberAsync(Data.ConversationId, Data.OutsiderId));
        await Db.SaveChangesAsync();
        Assert.Equal(2, (await repository.GetMembersAsync(Data.ConversationId)).Count);
        Assert.Single((await repository.GetByUserIdAsync(Data.OutsiderId, new PaginationParams())).Items);
        var member = await Db.ConversationMembers.SingleAsync(x => x.ConversationId == Data.ConversationId && x.UserId == Data.OutsiderId);
        member.IsArchived = true;
        await Db.SaveChangesAsync();
        Assert.Empty((await repository.GetByUserIdAsync(Data.OutsiderId, new PaginationParams())).Items);
        Assert.Single((await repository.GetByUserIdAsync(Data.OutsiderId, new PaginationParams(), isArchived: true)).Items);
        member.LeftAt = DateTime.UtcNow.AddSeconds(1);
        await Db.SaveChangesAsync();
        Assert.False(await repository.IsMemberAsync(Data.ConversationId, Data.OutsiderId));
        Assert.True(await repository.IsMemberAsync(Data.ConversationId, Data.OutsiderId, activeOnly: false));
        Assert.Single((await repository.GetByUserIdAsync(Data.OutsiderId, new PaginationParams(), activeMembersOnly: false, isArchived: null)).Items);
    }

    [SqlServerFact]
    public async Task CursorPaginationIsStableBoundedAndNeverLeaksAnotherConversation()
    {
        for (var index = 0; index < 5; index++)
        {
            Db.Messages.Add(new Message
            {
                ConversationId = Data.ConversationId, SenderId = Data.UserId,
                ClientMessageId = Guid.NewGuid(), Content = "Page " + index, IsDeleted = index == 2
            });
            Db.Messages.Add(new Message
            {
                ConversationId = Data.OtherConversationId, SenderId = Data.UserId,
                ClientMessageId = Guid.NewGuid(), Content = "Other"
            });
        }
        await Db.SaveChangesAsync();
        var repository = new MessageRepository(Db);
        var first = await repository.GetLatestMessagesAsync(Data.ConversationId, 2);
        Assert.Equal(2, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.NotNull(first.NextCursor);
        Assert.True(first.Items[0].Id > first.Items[1].Id);
        var second = await repository.GetMessagesBeforeIdAsync(Data.ConversationId, first.NextCursor!.Value, 2);
        var third = await repository.GetMessagesBeforeIdAsync(Data.ConversationId, second.NextCursor!.Value, 2);
        Assert.False(third.HasMore);
        Assert.Null(third.NextCursor);
        var all = first.Items.Concat(second.Items).Concat(third.Items).ToArray();
        Assert.Equal(5, all.Length);
        Assert.Equal(5, all.Select(x => x.Id).Distinct().Count());
        Assert.All(all, message => { Assert.Equal(Data.ConversationId, message.ConversationId); Assert.False(message.IsDeleted); });
        Assert.Equal(first.Items.Select(x => x.Id), (await repository.GetByConversationIdAsync(Data.ConversationId, 2)).Items.Select(x => x.Id));
        Assert.Empty((await repository.GetLatestMessagesAsync(long.MaxValue)).Items);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repository.GetLatestMessagesAsync(Data.ConversationId, 101));
    }

    [SqlServerFact]
    public async Task UnreadCountsUseMembershipCursorExcludeOwnAndDeletedMessages()
    {
        var conversations = new ConversationRepository(Db);
        await conversations.AddMemberAsync(new ConversationMember { ConversationId = Data.ConversationId, UserId = Data.OutsiderId, JoinedAt = DateTime.UtcNow });
        await Db.SaveChangesAsync();
        var incoming = new Message { ConversationId = Data.ConversationId, SenderId = Data.OutsiderId, ClientMessageId = Guid.NewGuid(), Content = "Incoming" };
        var own = new Message { ConversationId = Data.ConversationId, SenderId = Data.UserId, ClientMessageId = Guid.NewGuid(), Content = "Own" };
        Db.Messages.AddRange(incoming, own);
        await Db.SaveChangesAsync();
        var repository = new MessageRepository(Db);
        Assert.Equal(1, await repository.CountUnreadAsync(Data.ConversationId, Data.UserId));
        Assert.Equal(0, await repository.CountUnreadAsync(Data.OtherConversationId, Data.OutsiderId));
        Assert.Equal(incoming.Id, (await repository.GetByClientMessageIdAsync(Data.OutsiderId, incoming.ClientMessageId))!.Id);
        Assert.Null(await repository.GetByClientMessageIdAsync(Data.UserId, incoming.ClientMessageId));
        var member = await Db.ConversationMembers.SingleAsync(x => x.ConversationId == Data.ConversationId && x.UserId == Data.UserId);
        member.LastReadMessageId = incoming.Id;
        await Db.SaveChangesAsync();
        Assert.Equal(0, await repository.CountUnreadAsync(Data.ConversationId, Data.UserId));
        member.LastReadMessageId = null;
        incoming.IsDeleted = true;
        await Db.SaveChangesAsync();
        Assert.Equal(0, await repository.CountUnreadAsync(Data.ConversationId, Data.UserId));
        Assert.NotNull(await repository.GetByClientMessageIdAsync(Data.OutsiderId, incoming.ClientMessageId)); // Dedup kể cả đã xóa.
        member.LeftAt = DateTime.UtcNow.AddSeconds(1);
        await Db.SaveChangesAsync();
        Assert.Equal(0, await repository.CountUnreadAsync(Data.ConversationId, Data.UserId));
    }

    [SqlServerFact]
    public async Task AuditLogIsAppendOnlyAndSupportsBoundedQueries()
    {
        var repository = new AuditLogRepository(Db);
        var from = DateTime.UtcNow.AddMinutes(-1);
        var log = new AuditLog { UserId = Data.UserId, Action = "SyntheticAction", EntityName = "SyntheticEntity", EntityId = "123", IsSuccess = true };
        await repository.AddAsync(log);
        Assert.Empty((await repository.GetByUserIdAsync(Data.UserId, new PaginationParams())).Items);
        await Db.SaveChangesAsync();
        var to = DateTime.UtcNow.AddMinutes(1);
        Assert.Single((await repository.GetByUserIdAsync(Data.UserId, new PaginationParams())).Items);
        Assert.Contains((await repository.GetByEntityAsync("SyntheticEntity", "123", new PaginationParams())).Items, x => x.Id == log.Id);
        Assert.Contains((await repository.GetByDateRangeAsync(from, to, new PaginationParams())).Items, x => x.Id == log.Id);
        Assert.Single((await repository.SearchAsync(new AuditLogQuery(new PaginationParams(), UserId: Data.UserId,
            Action: "SyntheticAction", FromUtc: from, ToUtc: to, IsSuccess: true))).Items);
        Assert.Empty((await repository.SearchAsync(new AuditLogQuery(new PaginationParams(), UserId: Data.UserId, IsSuccess: false))).Items);
        Assert.DoesNotContain(repository.GetType().GetMethods(), method => method.Name is "Update" or "Remove");
    }
}
