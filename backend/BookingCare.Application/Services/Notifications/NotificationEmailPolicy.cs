using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Notifications;
public sealed class NotificationEmailPolicy(NotificationOptions options)
{
    public bool CanSend(NotificationRecipient? recipient) => options.EnableEmailNotifications && recipient is {IsActive:true,IsDeleted:false} &&
        options.AllowedEmailRecipients.Contains(recipient.Email,StringComparer.OrdinalIgnoreCase);
    public static bool EmailType(NotificationType type)=>type is NotificationType.AppointmentCreated or NotificationType.AppointmentConfirmed or
        NotificationType.AppointmentCancelled or NotificationType.AppointmentRejected or NotificationType.AppointmentRescheduled or NotificationType.AppointmentReminder;
}
