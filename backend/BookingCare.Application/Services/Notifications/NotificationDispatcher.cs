using BookingCare.Application.Common;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Options;
using Microsoft.Extensions.Logging;
namespace BookingCare.Application.Services.Notifications;
public sealed class NotificationDispatcher(INotificationRepository notifications,IUserRepository users,IUnitOfWork work,ScheduleClock clock,
    TimeProvider time,NotificationOptions options,INotificationRealtimeSender realtime,ILogger<NotificationDispatcher> logger)
{
    // Worker supplies a fresh scope per item: an invalidated UoW never poisons the rest of a batch.
    public async Task<IReadOnlyList<long>> CandidatesAsync(CancellationToken ct)
    {var now=clock.Now;return await notifications.DispatchCandidatesAsync(time.GetUtcNow().UtcDateTime,now.Date,now.Time,options.BatchSize,ct);}
    public async Task PublishAsync(long id,CancellationToken ct)
    {
        int? userId=null;
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);
            // Appointment writers take this same lock before changing eligibility/status.
            await users.LockAdministrationAsync(ct);
            var now=clock.Now;
            var item=await notifications.GetEligibleForProcessingAsync(id,time.GetUtcNow().UtcDateTime,now.Date,now.Time,false,ct);
            if(item is not null)
            {
                item.PublishedAt=time.GetUtcNow().UtcDateTime;userId=item.UserId;
                await work.SaveChangesAsync(ct);
            }
            await work.CommitTransactionAsync(ct);
        }
        catch
        {
            if(work.HasActiveTransaction){try{await work.RollbackTransactionAsync(CancellationToken.None);}catch{}}
            throw;
        }
        if(!userId.HasValue||!options.EnableRealtimeNotifications)return;
        try
        {
            await realtime.SendAsync(userId.Value,"NotificationReceived",id.ToString(System.Globalization.CultureInfo.InvariantCulture),ct);
            await realtime.SendAsync(userId.Value,"UnreadCountChanged",null,ct);
        }
        catch(Exception e) when(e is not OperationCanceledException || !ct.IsCancellationRequested)
        {logger.LogWarning("Published notification signal failed ({FailureType}).",e.GetType().Name);}
    }
}
