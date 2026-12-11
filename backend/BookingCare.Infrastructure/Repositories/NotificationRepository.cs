using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class NotificationRepository(AppDbContext context) : EntityRepository<Notification, long>(context), INotificationRepository
{
    public Task LockDedupAsync(string key,CancellationToken ct=default)
    {
        if(Context.Database.CurrentTransaction is null)throw new InvalidOperationException("Transaction required.");
        var resource="BookingCare:Notification:"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)));
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @result<0 THROW 51000,'Notification lock unavailable',1;
            """,ct);
    }
    public Task<BookingCare.Application.DTOs.Notifications.NotificationRecipient?> GetRecipientAsync(int userId,CancellationToken ct=default) =>
        Context.Users.AsNoTracking().Where(u=>u.Id==userId).Select(u=>new BookingCare.Application.DTOs.Notifications.NotificationRecipient(u.Id,u.Email,u.IsActive,u.IsDeleted)).SingleOrDefaultAsync(ct);
    public Task<BookingCare.Application.DTOs.Notifications.AppointmentNoticeContext?> GetAppointmentContextAsync(int id,CancellationToken ct=default) =>
        Context.Appointments.AsNoTracking().Where(a=>a.Id==id).Select(a=>new BookingCare.Application.DTOs.Notifications.AppointmentNoticeContext(
            a.Id,a.AppointmentCode,a.Patient.UserId,a.Doctor.UserId,a.TimeSlot.DoctorSchedule.WorkDate,a.TimeSlot.StartTime,a.Status,a.RescheduledFromId)).SingleOrDefaultAsync(ct);
    private static readonly System.Linq.Expressions.Expression<Func<Notification,BookingCare.Application.DTOs.Notifications.NotificationDto>> Dto =
        n=>new(n.Id.ToString(),n.Type,n.Title,n.Content,n.IsRead,n.ReadAt,n.AppointmentId,n.ReferenceType,n.ReferenceId,n.CreatedAt,n.PublishedAt);
    public Task<PagedResult<BookingCare.Application.DTOs.Notifications.NotificationDto>> SearchVisibleAsync(int userId,NotificationQueryParams q,DateTime now,DateTime? fromUtc,DateTime? toUtc,CancellationToken ct=default)
    {
        var source=Visible(userId,now);
        if(q.IsRead.HasValue)source=source.Where(n=>n.IsRead==q.IsRead);
        if(q.Type.HasValue)source=source.Where(n=>n.Type==q.Type);
        if(fromUtc.HasValue)source=source.Where(n=>n.PublishedAt>=fromUtc);
        if(toUtc.HasValue)source=source.Where(n=>n.PublishedAt<toUtc);
        return QueryPaging.PageAsync(source.OrderByDescending(n=>n.PublishedAt).ThenByDescending(n=>n.Id),Dto,q.Pagination,ct);
    }
    public Task<BookingCare.Application.DTOs.Notifications.NotificationDto?> GetVisibleAsync(int userId,long id,DateTime now,CancellationToken ct=default) =>
        Visible(userId,now).Where(n=>n.Id==id).Select(Dto).SingleOrDefaultAsync(ct);
    // Purpose-specific conditional SQL update. Caller owns the transaction, no tracked graph or SaveChanges here.
    public Task<int> MarkReadAsync(int userId,long? id,DateTime now,CancellationToken ct=default) =>
        Visible(userId,now).Where(n=>!n.IsRead&&(!id.HasValue||n.Id==id))
            .ExecuteUpdateAsync(set=>set.SetProperty(n=>n.IsRead,true).SetProperty(n=>n.ReadAt,now),ct);
    private IQueryable<Notification> Eligible(DateTime now,DateOnly today,TimeOnly localTime)
    {
        return Context.Notifications.Where(n=>n.User.IsActive&&!n.User.IsDeleted&&
            (n.Type!=NotificationType.AppointmentReminder ||
                n.ScheduledAt!=null&&n.Appointment!=null&&n.Appointment.Status==AppointmentStatus.Confirmed&&
                (n.Appointment.TimeSlot.DoctorSchedule.WorkDate>today||n.Appointment.TimeSlot.DoctorSchedule.WorkDate==today&&n.Appointment.TimeSlot.StartTime>localTime)&&
                !Context.Notifications.Any(other=>other.UserId==n.UserId&&other.AppointmentId==n.AppointmentId&&other.Type==NotificationType.AppointmentReminder&&
                    other.ScheduledAt<=now&&other.ScheduledAt>n.ScheduledAt)));
    }
    public async Task<IReadOnlyList<long>> DispatchCandidatesAsync(DateTime now,DateOnly today,TimeOnly localTime,int limit,CancellationToken ct=default) =>
        await Eligible(now,today,localTime).AsNoTracking().Where(n=>n.PublishedAt==null&&(n.ScheduledAt==null||n.ScheduledAt<=now))
            .OrderBy(n=>n.ScheduledAt??n.CreatedAt).ThenBy(n=>n.Id).Select(n=>n.Id).Take(QueryPaging.Limit(limit)).ToListAsync(ct);
    public async Task<IReadOnlyList<long>> EmailCandidatesAsync(DateTime now,DateOnly today,TimeOnly localTime,int limit,int maxRetries,CancellationToken ct=default) =>
        await Eligible(now,today,localTime).AsNoTracking().Where(n=>n.PublishedAt!=null&&n.PublishedAt<=now&&(n.ScheduledAt==null||n.ScheduledAt<=now)&&
            (n.EmailStatus==EmailDeliveryStatus.Pending||n.EmailStatus==EmailDeliveryStatus.Failed&&n.RetryCount<maxRetries))
            .OrderBy(n=>n.PublishedAt).ThenBy(n=>n.Id).Select(n=>n.Id).Take(QueryPaging.Limit(limit)).ToListAsync(ct);
    public Task<Notification?> GetEligibleForProcessingAsync(long id,DateTime now,DateOnly today,TimeOnly localTime,bool email,CancellationToken ct=default) =>
        Eligible(now,today,localTime).AsTracking().Where(n=>n.Id==id&&(email?
            n.PublishedAt!=null&&n.PublishedAt<=now&&(n.ScheduledAt==null||n.ScheduledAt<=now):
            n.PublishedAt==null&&(n.ScheduledAt==null||n.ScheduledAt<=now))).SingleOrDefaultAsync(ct);

    private IQueryable<Notification> Visible(int userId, DateTime utcNow)
    {
        QueryPaging.Utc(utcNow);
        return Query().Where(x => x.UserId == userId && x.PublishedAt != null && x.PublishedAt <= utcNow &&
            (x.ScheduledAt == null || x.ScheduledAt <= utcNow));
    }

    public Task<PagedResult<Notification>> GetByUserIdAsync(int userId, DateTime utcNow, PaginationParams pagination, bool? isRead = null, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Visible(userId, utcNow).Where(x => !isRead.HasValue || x.IsRead == isRead.Value)
            .OrderByDescending(x => x.PublishedAt).ThenByDescending(x => x.Id), pagination, cancellationToken);

    public Task<PagedResult<Notification>> GetUnreadAsync(int userId, DateTime utcNow, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        GetByUserIdAsync(userId, utcNow, pagination, false, cancellationToken);

    public Task<int> CountUnreadAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Visible(userId, utcNow).CountAsync(x => !x.IsRead, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetDueNotificationsAsync(DateTime utcNow, int limit = 100, bool tracking = false, CancellationToken cancellationToken = default)
    {
        QueryPaging.Utc(utcNow);
        return await Query(tracking).Where(x => x.PublishedAt == null && (x.ScheduledAt == null || x.ScheduledAt <= utcNow))
            .OrderBy(x => x.ScheduledAt ?? x.CreatedAt).ThenBy(x => x.Id).Take(QueryPaging.Limit(limit)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Notification>> GetPendingEmailsAsync(DateTime utcNow, int limit = 100, int maxRetries = 3, bool tracking = false, CancellationToken cancellationToken = default)
    {
        QueryPaging.Utc(utcNow);
        if (maxRetries < 1) throw new ArgumentOutOfRangeException(nameof(maxRetries));
        return await Query(tracking).Where(x => x.PublishedAt != null && x.PublishedAt <= utcNow &&
            (x.ScheduledAt == null || x.ScheduledAt <= utcNow) && x.RetryCount < maxRetries &&
            (x.EmailStatus == EmailDeliveryStatus.Pending || x.EmailStatus == EmailDeliveryStatus.Failed))
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Take(QueryPaging.Limit(limit)).ToListAsync(cancellationToken);
    }

    public Task<Notification?> GetByDeduplicationKeyAsync(string key, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).SingleOrDefaultAsync(x => x.DeduplicationKey == key, cancellationToken);
}
