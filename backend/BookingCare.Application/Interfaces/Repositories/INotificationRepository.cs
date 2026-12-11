using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface INotificationRepository : IAddRepository<Notification>, IUpdateRepository<Notification>
{
    Task LockDedupAsync(string key,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Notifications.NotificationRecipient?> GetRecipientAsync(int userId,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Notifications.AppointmentNoticeContext?> GetAppointmentContextAsync(int id,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Notifications.NotificationDto>> SearchVisibleAsync(int userId,NotificationQueryParams query,DateTime now,DateTime? fromUtc,DateTime? toUtc,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Notifications.NotificationDto?> GetVisibleAsync(int userId,long id,DateTime now,CancellationToken ct=default);
    Task<int> MarkReadAsync(int userId,long? id,DateTime now,CancellationToken ct=default);
    Task<IReadOnlyList<long>> DispatchCandidatesAsync(DateTime now,DateOnly today,TimeOnly localTime,int limit,CancellationToken ct=default);
    Task<IReadOnlyList<long>> EmailCandidatesAsync(DateTime now,DateOnly today,TimeOnly localTime,int limit,int maxRetries,CancellationToken ct=default);
    Task<Notification?> GetEligibleForProcessingAsync(long id,DateTime now,DateOnly today,TimeOnly localTime,bool email,CancellationToken ct=default);
    Task<Notification?> GetByIdAsync(long id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<Notification>> GetByUserIdAsync(int userId, DateTime utcNow, PaginationParams pagination, bool? isRead = null, CancellationToken cancellationToken = default);
    Task<PagedResult<Notification>> GetUnreadAsync(int userId, DateTime utcNow, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetDueNotificationsAsync(DateTime utcNow, int limit = 100, bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetPendingEmailsAsync(DateTime utcNow, int limit = 100, int maxRetries = 3, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Notification?> GetByDeduplicationKeyAsync(string key, bool tracking = false, CancellationToken cancellationToken = default);
}
