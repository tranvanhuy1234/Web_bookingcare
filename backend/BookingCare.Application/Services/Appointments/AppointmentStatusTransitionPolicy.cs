using BookingCare.Application.Interfaces.Common;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Appointments;
public sealed class AppointmentStatusTransitionPolicy : IAppointmentStatusTransitionPolicy
{
    public bool CanTransition(AppointmentStatus from, AppointmentStatus to) => from switch
    {
        AppointmentStatus.Pending => to is AppointmentStatus.Confirmed or AppointmentStatus.Rejected or AppointmentStatus.Cancelled,
        AppointmentStatus.Confirmed => to is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.NoShow or AppointmentStatus.Rescheduled,
        _ => false
    };
}
