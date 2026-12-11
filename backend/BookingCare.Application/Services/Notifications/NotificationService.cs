using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Services.Users;
using Microsoft.Extensions.Logging;
namespace BookingCare.Application.Services.Notifications;
public sealed class NotificationService(INotificationRepository notifications,IUnitOfWork work,UserManagementGuard guard,ScheduleClock clock,
    TimeProvider time,INotificationRealtimeSender realtime,ILogger<NotificationService> logger):INotificationService
{
    public async Task<PagedResult<NotificationDto>> ListAsync(NotificationQueryParams query,CancellationToken ct=default)
    {
        if(query.Type.HasValue&&!Enum.IsDefined(query.Type.Value))throw new ValidationException("Loại thông báo không hợp lệ.","INVALID_NOTIFICATION_TYPE");
        if(query.FromDate==DateOnly.MinValue||query.FromDate>query.ToDate||query.ToDate==DateOnly.MaxValue)throw new ValidationException("Khoảng ngày không hợp lệ.","INVALID_NOTIFICATION_DATE_RANGE");
        var user=await guard.CurrentAsync(ct);
        DateTime? from=query.FromDate.HasValue?clock.ToUtc(query.FromDate.Value,TimeOnly.MinValue):null;
        DateTime? to=query.ToDate.HasValue?clock.ToUtc(query.ToDate.Value.AddDays(1),TimeOnly.MinValue):null;
        return await notifications.SearchVisibleAsync(user.Id,query,time.GetUtcNow().UtcDateTime,from,to,ct);
    }
    public async Task<NotificationDto> DetailAsync(long id,CancellationToken ct=default)
    {
        var user=await guard.CurrentAsync(ct);
        return await notifications.GetVisibleAsync(user.Id,id,time.GetUtcNow().UtcDateTime,ct)??throw Missing();
    }
    public async Task<UnreadCountDto> CountAsync(CancellationToken ct=default)
    { var user=await guard.CurrentAsync(ct);return new(await notifications.CountUnreadAsync(user.Id,time.GetUtcNow().UtcDateTime,cancellationToken:ct)); }
    public async Task ReadAsync(long? id,CancellationToken ct=default)
    {
        var user=await guard.CurrentAsync(ct);
        if(id.HasValue)
        {
            var item=await notifications.GetVisibleAsync(user.Id,id.Value,time.GetUtcNow().UtcDateTime,ct)??throw Missing();
            if(item.IsRead)return;
        }
        int changed;
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);
            changed=await notifications.MarkReadAsync(user.Id,id,time.GetUtcNow().UtcDateTime,ct);
            await work.CommitTransactionAsync(ct); // ExecuteUpdate already wrote; no redundant SaveChanges.
        }
        catch
        {
            if(work.HasActiveTransaction){try{await work.RollbackTransactionAsync(CancellationToken.None);}catch{}}
            throw;
        }
        if(changed==0)return;
        try
        {
            await realtime.SendAsync(user.Id,id.HasValue?"NotificationRead":"AllNotificationsRead",id?.ToString(System.Globalization.CultureInfo.InvariantCulture),ct);
            await realtime.SendAsync(user.Id,"UnreadCountChanged",null,ct);
        }
        catch(Exception e) when(e is not OperationCanceledException || !ct.IsCancellationRequested)
        { logger.LogWarning("Notification read invalidation failed ({FailureType}).",e.GetType().Name); }
    }
    private static NotFoundException Missing()=>new("Không tìm thấy thông báo.","NOTIFICATION_NOT_FOUND");
}
