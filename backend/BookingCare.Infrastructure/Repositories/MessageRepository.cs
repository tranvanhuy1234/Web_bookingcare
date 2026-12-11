using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class MessageRepository(AppDbContext context) : EntityRepository<Message, long>(context), IMessageRepository
{
    private static readonly System.Linq.Expressions.Expression<Func<Message,MessageRecord>> Record =
        m=>new(m,m.Sender.FullName,m.ReplyToMessage==null?null:new MessageReplyDto(m.ReplyToMessage.Id.ToString(),m.ReplyToMessage.Sender.FullName,m.ReplyToMessage.MessageType,
            m.ReplyToMessage.IsDeleted?null:m.ReplyToMessage.MessageType==MessageType.Text?
                (m.ReplyToMessage.Content!.Length>120?m.ReplyToMessage.Content.Substring(0,120):m.ReplyToMessage.Content):null,m.ReplyToMessage.IsDeleted));
    public Task<Message?> GetChatMessageAsync(long conversationId,long id,bool tracking=false,CancellationToken ct=default)=>
        (tracking?Context.Messages.AsTracking():Context.Messages.AsNoTracking()).SingleOrDefaultAsync(m=>m.ConversationId==conversationId&&m.Id==id,ct);
    public Task<MessageRecord?> GetChatRecordAsync(long conversationId,long id,CancellationToken ct=default)=>
        Context.Messages.AsNoTracking().Where(m=>m.ConversationId==conversationId&&m.Id==id).Select(Record).SingleOrDefaultAsync(ct);
    public async Task<CursorPagedResult<MessageRecord>> GetChatPageAsync(long conversationId,long? before,long? after,int pageSize,CancellationToken ct=default)
    {
        QueryPaging.Limit(pageSize);
        var q=Context.Messages.AsNoTracking().Where(m=>m.ConversationId==conversationId);
        if(before.HasValue)q=q.Where(m=>m.Id<before);
        if(after.HasValue)q=q.Where(m=>m.Id>after);
        var ordered=after.HasValue?q.OrderBy(m=>m.Id):q.OrderByDescending(m=>m.Id);
        var rows=await ordered.Take(pageSize+1).Select(Record).ToListAsync(ct);var more=rows.Count>pageSize;
        if(more)rows.RemoveAt(rows.Count-1);
        return new(rows,more?rows[^1].Message.Id:null,more);
    }
    protected override IQueryable<Message> Source => Context.Messages.Where(x => !x.IsDeleted);

    public Task<CursorPagedResult<Message>> GetByConversationIdAsync(long conversationId, int pageSize = 30, CancellationToken cancellationToken = default) =>
        GetLatestMessagesAsync(conversationId, pageSize, cancellationToken);

    public Task<CursorPagedResult<Message>> GetLatestMessagesAsync(long conversationId, int pageSize = 30, CancellationToken cancellationToken = default) =>
        GetPageAsync(conversationId, null, pageSize, cancellationToken);

    public Task<CursorPagedResult<Message>> GetMessagesBeforeIdAsync(long conversationId, long beforeId, int pageSize = 30, CancellationToken cancellationToken = default)
    {
        if (beforeId < 1) throw new ArgumentOutOfRangeException(nameof(beforeId));
        return GetPageAsync(conversationId, beforeId, pageSize, cancellationToken);
    }

    private async Task<CursorPagedResult<Message>> GetPageAsync(long conversationId, long? beforeId, int pageSize, CancellationToken cancellationToken)
    {
        QueryPaging.Limit(pageSize);
        var items = await Query().Where(x => x.ConversationId == conversationId && (!beforeId.HasValue || x.Id < beforeId.Value))
            .OrderByDescending(x => x.Id).Take(pageSize + 1).ToListAsync(cancellationToken);
        var hasMore = items.Count > pageSize;
        if (hasMore) items.RemoveAt(items.Count - 1);
        return new CursorPagedResult<Message>(items, hasMore ? items[^1].Id : null, hasMore);
    }

    // Giữ cả bản ghi đã xóa mềm để dedup đúng unique key (SenderId,ClientMessageId).
    public Task<Message?> GetByClientMessageIdAsync(int senderId, Guid clientMessageId, bool tracking = false, CancellationToken cancellationToken = default) =>
        (tracking ? Context.Messages.AsTracking() : Context.Messages.AsNoTracking())
            .SingleOrDefaultAsync(x => x.SenderId == senderId && x.ClientMessageId == clientMessageId, cancellationToken);

    public Task<int> CountUnreadAsync(long conversationId, int userId, CancellationToken cancellationToken = default) =>
        Query().CountAsync(message => message.ConversationId == conversationId && message.SenderId != userId &&
            Context.ConversationMembers.Any(member => member.ConversationId == conversationId && member.UserId == userId &&
                member.LeftAt == null && message.Id > (member.LastReadMessageId ?? 0)), cancellationToken);
}
