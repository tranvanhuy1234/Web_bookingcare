using BookingCare.Domain.Enums;
namespace BookingCare.Application.Interfaces.Common;
public interface IAppointmentStatusTransitionPolicy { bool CanTransition(AppointmentStatus from, AppointmentStatus to); }
public interface IAppointmentCodeGenerator { string Generate(DateOnly workDate); }
