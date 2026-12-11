using BookingCare.Domain.Enums;

namespace BookingCare.Application.Models.Statistics;

public sealed record AppointmentStatusCount(AppointmentStatus Status, int Count);
public sealed record AppointmentDateCount(DateOnly WorkDate, int Count);
public sealed record AppointmentSpecialtyCount(int SpecialtyId, string SpecialtyName, int Count);
