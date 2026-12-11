using BookingCare.Application.DTOs.Appointments;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.DTOs.Notifications;
public sealed record NotificationDto(string Id,NotificationType Type,string Title,string Content,bool IsRead,DateTime? ReadAt,
    int? AppointmentId,string? ReferenceType,string? ReferenceId,DateTime CreatedAt,DateTime? PublishedAt);
public sealed record UnreadCountDto(int UnreadCount);
public enum AppointmentNoticeKind { Created,Confirmed,Rejected,Cancelled,Rescheduled,Completed,NoShow }
public sealed record AppointmentNoticeEvent(int AppointmentId,AppointmentNoticeKind Kind,AppointmentActor Actor,int ActorUserId,int? OldAppointmentId=null);
public sealed record AppointmentNoticeContext(int Id,string Code,int PatientUserId,int DoctorUserId,DateOnly WorkDate,TimeOnly StartTime,
    AppointmentStatus Status,int? RescheduledFromId);
public sealed record NotificationRecipient(int Id,string Email,bool IsActive,bool IsDeleted);
public sealed record NotificationTemplate(NotificationType Type,string Title,string Content,string ReferenceType,string ReferenceId);
public sealed record NotificationEmailTemplate(string Subject,string Html,string PlainText);
