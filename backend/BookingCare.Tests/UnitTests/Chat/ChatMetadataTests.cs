using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.UnitTests.Chat;
public sealed class ChatMetadataTests
{
    static AppDbContext Db()=>new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
    [Fact]public void Conversation_card_filter_sort_and_page_translate_without_database()
    {
        using var db=Db();var repo=new ConversationRepository(db);
        var owned=(IQueryable<Conversation>)typeof(ConversationRepository).GetMethod("Owned",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repo,[new ChatUserScope(10,true,false,true)])!;
        var card=(Expression<Func<Conversation,ConversationCard>>)typeof(ConversationRepository).GetMethod("Card",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[10])!;
        var query=owned.Select(card).Where(c=>!c.IsArchived&&c.UnreadCount>0&&(c.ParticipantName.Contains("doctor")||c.AppointmentCode.Contains("BC"))).OrderByDescending(c=>c.LastMessageAt??c.CreatedAt).ThenByDescending(c=>c.Id).Skip(20).Take(20);
        var sql=query.ToQueryString();Assert.Contains("OFFSET",sql);Assert.Contains("COUNT(",sql);Assert.Contains("IsArchived",sql);Assert.Contains("LastReadMessageId",sql);
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact]public void Message_cursor_projection_keeps_tombstones_and_scoped_reply_without_connection()
    {
        using var db=Db();
        var projection=(Expression<Func<Message,MessageRecord>>)typeof(MessageRepository).GetField("Record",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        var sql=db.Messages.Where(m=>m.ConversationId==ChatHarness.Id&&m.Id<ChatHarness.Id+100).OrderByDescending(m=>m.Id).Take(31).Select(projection).ToQueryString();
        Assert.Contains("TOP",sql);Assert.Contains("ConversationId",sql);Assert.Contains("LEFT JOIN",sql);Assert.Contains("IsDeleted",sql);
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact]public void Existing_composite_constraints_and_idempotency_index_remain_in_model()
    {
        using var db=Db();var msg=db.Model.FindEntityType(typeof(Message))!;
        Assert.Contains(msg.GetIndexes(),i=>i.IsUnique&&i.Properties.Select(p=>p.Name).SequenceEqual(new[]{"SenderId","ClientMessageId"}));
        Assert.Contains(msg.GetForeignKeys(),f=>f.Properties.Select(p=>p.Name).SequenceEqual(new[]{"ConversationId","ReplyToMessageId"}));
        Assert.Contains(msg.GetForeignKeys(),f=>f.Properties.Select(p=>p.Name).SequenceEqual(new[]{"ConversationId","SenderId"}));
        Assert.Null(msg.FindProperty("RowVersion"));Assert.Empty(msg.GetDeclaredQueryFilters());
    }
    [Fact]public void Cursor_json_is_string_not_rounded_number()
    {
        var json=JsonSerializer.Serialize(new CursorPagedResult<string>([],ChatHarness.Id,true));
        Assert.Contains("\"NextCursor\":\"9007199254740993\"",json);
    }
}
