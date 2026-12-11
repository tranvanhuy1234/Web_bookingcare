using BookingCare.Application.Interfaces.Chat;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Infrastructure.Persistence;
public sealed class ChatPersistenceErrors:IChatPersistenceErrors
{
    public string? ConflictCode(Exception e)
    {
        if(e is DbUpdateConcurrencyException)return "CONCURRENCY_CONFLICT";
        var sql=Find(e);if(sql is {Number:1205 or 1222 or 51000})return "RESOURCE_BUSY";
        if(sql is not {Number:2601 or 2627})return null;
        if(sql.Message.Contains("IX_Conversations_AppointmentId",StringComparison.Ordinal))return "CONVERSATION_EXISTS";
        if(sql.Message.Contains("IX_Messages_SenderId_ClientMessageId",StringComparison.Ordinal))return "CLIENT_MESSAGE_ID_CONFLICT";
        if(sql.Message.Contains("IX_Notifications_DeduplicationKey",StringComparison.Ordinal))return "NOTIFICATION_DUPLICATE";
        return null;
    }
    private static SqlException? Find(Exception? e)=>e is null?null:e as SqlException??Find(e.InnerException);
}
