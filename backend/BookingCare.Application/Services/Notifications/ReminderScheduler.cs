using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Notifications;
public sealed class ReminderScheduler(INotificationCreator creator,ScheduleClock clock,TimeProvider time,NotificationOptions options)
{
    public async Task ScheduleAsync(AppointmentNoticeContext a,CancellationToken ct=default)
    {
        if(!options.EnableReminderNotifications||a.Status!=AppointmentStatus.Confirmed)return;
        var start=clock.ToUtc(a.WorkDate,a.StartTime);var now=time.GetUtcNow().UtcDateTime;
        foreach(var hours in options.ReminderHours.OrderDescending())
        {
            var due=start.AddHours(-hours);
            if(due<now||start<=now)continue;
            await creator.CreateAsync(a,AppointmentNoticeKind.Confirmed,a.PatientUserId,false,$"Appointment:{a.Id}:Reminder{hours}H:{a.PatientUserId}",due,ct);
        }
    }
}
