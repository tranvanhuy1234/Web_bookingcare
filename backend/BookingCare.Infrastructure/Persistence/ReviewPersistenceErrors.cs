using BookingCare.Application.Interfaces.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Infrastructure.Persistence;
public sealed class ReviewPersistenceErrors:IReviewPersistenceErrors
{
    public string? ConflictCode(Exception error)
    {
        if(error is DbUpdateConcurrencyException)return "CONCURRENCY_CONFLICT";
        var sql=Find(error);
        if(sql is {Number:1205 or 1222 or 51000})return "RESOURCE_BUSY";
        if(sql is not {Number:2601 or 2627})return null;
        if(sql.Message.Contains("IX_Reviews_AppointmentId",StringComparison.Ordinal))return "REVIEW_ALREADY_EXISTS";
        if(sql.Message.Contains("IX_Notifications_DeduplicationKey",StringComparison.Ordinal))return "NOTIFICATION_DUPLICATE";
        return null;
    }
    private static SqlException? Find(Exception? e)=>e is null?null:e as SqlException??Find(e.InnerException);
}
