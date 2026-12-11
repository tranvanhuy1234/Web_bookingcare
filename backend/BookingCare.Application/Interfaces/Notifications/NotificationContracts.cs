using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Notifications;
public interface INotificationService
{
    Task<PagedResult<NotificationDto>> ListAsync(NotificationQueryParams query,CancellationToken ct=default);
    Task<NotificationDto> DetailAsync(long id,CancellationToken ct=default);
    Task<UnreadCountDto> CountAsync(CancellationToken ct=default);
    Task ReadAsync(long? id,CancellationToken ct=default);
}
public interface INotificationCreator
{
    Task CreateChatAsync(BookingCare.Application.DTOs.Chat.ChatNotice notice,string key,CancellationToken ct=default);
    Task CreateReviewAsync(BookingCare.Application.DTOs.Reviews.ReviewNoticeEvent notice,int userId,bool doctor,string key,CancellationToken ct=default);
    Task CreateAsync(AppointmentNoticeContext context,AppointmentNoticeKind kind,int userId,bool doctor,string key,DateTime? scheduledAt,CancellationToken ct=default);
}
public interface INotificationTemplateFactory
{
    NotificationTemplate CreateChat(long conversationId);
    NotificationTemplate CreateReview(BookingCare.Application.DTOs.Reviews.ReviewNoticeEvent notice,bool doctor);
    NotificationTemplate Create(AppointmentNoticeContext context,AppointmentNoticeKind kind,bool doctor,bool reminder);
}
public interface IAppointmentNotificationHandler { Task HandleAsync(AppointmentNoticeEvent notice,CancellationToken ct=default); }
public interface INotificationRealtimeSender
{
    Task SendAsync(int userId,string eventName,string? notificationId,CancellationToken ct=default);
}
