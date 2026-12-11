using BookingCare.Domain.Enums;

namespace BookingCare.Infrastructure.Repositories.Common;

internal static class AppointmentStates
{
    // Khớp filtered unique index giai đoạn 2. Dùng Contains để EF sinh SQL IN.
    internal static readonly AppointmentStatus[] Occupying =
        BookingCare.Application.Common.ScheduleRules.Occupying;
}
