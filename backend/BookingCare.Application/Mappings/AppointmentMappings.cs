using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Mappings;
public static class AppointmentMappings
{
    public static AppointmentDto Map(AppointmentSnapshot a, AppointmentActor actor, DateTime now, ScheduleClock clock, AppointmentOptions options)
    {
        var start=clock.ToUtc(a.WorkDate,a.StartTime); var end=clock.ToUtc(a.WorkDate,a.EndTime);
        var manager=actor!=AppointmentActor.Patient;
        return new() {
            Id=a.Id,AppointmentCode=a.AppointmentCode,DoctorId=a.DoctorId,DoctorName=a.DoctorName,DoctorAvatarUrl=a.DoctorAvatarUrl,
            SpecialtyId=a.SpecialtyId,SpecialtyName=a.SpecialtyName,TimeSlotId=a.TimeSlotId,WorkDate=a.WorkDate,StartTime=a.StartTime,EndTime=a.EndTime,
            Status=a.Status,ConsultationFee=a.ConsultationFee,Reason=a.Reason,CancellationReason=a.CancellationReason,
            CreatedAt=a.CreatedAt,UpdatedAt=a.UpdatedAt,ConfirmedAt=a.ConfirmedAt,CancelledAt=a.CancelledAt,CompletedAt=a.CompletedAt,
            RescheduledFromId=a.RescheduledFromId,RescheduledToId=a.RescheduledToId,RowVersion=Convert.ToBase64String(a.RowVersion),
            Patient=manager?new(a.PatientId,a.PatientName??"",a.PhoneNumber,a.DateOfBirth,a.Gender):null,
            CanCancel=AppointmentRules.CanCancel(actor,a.Status,now,start,options),
            CanReschedule=AppointmentRules.CanReschedule(actor,a.Status,now,start,options),
            CanConfirm=manager&&a.Status==AppointmentStatus.Pending&&now<start,
            CanReject=manager&&a.Status==AppointmentStatus.Pending,
            CanComplete=manager&&a.Status==AppointmentStatus.Confirmed&&now>=end,
            CanMarkNoShow=manager&&a.Status==AppointmentStatus.Confirmed&&now>=end
        };
    }
}
