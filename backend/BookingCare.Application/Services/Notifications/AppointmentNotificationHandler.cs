using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Repositories;
namespace BookingCare.Application.Services.Notifications;
public sealed class AppointmentNotificationHandler(INotificationRepository notifications,INotificationCreator creator,ReminderScheduler reminders):IAppointmentNotificationHandler
{
    public async Task HandleAsync(AppointmentNoticeEvent e,CancellationToken ct=default)
    {
        var a=await notifications.GetAppointmentContextAsync(e.AppointmentId,ct)??throw new InvalidOperationException("Saved appointment context is missing.");
        var recipients=new Dictionary<int,bool>{{a.PatientUserId,false}};
        if(e.Kind is AppointmentNoticeKind.Created or AppointmentNoticeKind.Rescheduled ||
            e.Kind is AppointmentNoticeKind.Confirmed or AppointmentNoticeKind.Rejected or AppointmentNoticeKind.Cancelled && e.Actor is AppointmentActor.Admin or AppointmentActor.Patient)
            recipients.TryAdd(a.DoctorUserId,true);
        foreach(var (user,doctor) in recipients)
        {
            var key=e.Kind==AppointmentNoticeKind.Rescheduled?$"Appointment:{e.OldAppointmentId}:Rescheduled:{a.Id}:{user}":$"Appointment:{a.Id}:{e.Kind}:{user}";
            await creator.CreateAsync(a,e.Kind,user,doctor,key,null,ct);
        }
        if(e.Kind==AppointmentNoticeKind.Confirmed)await reminders.ScheduleAsync(a,ct);
    }
}
