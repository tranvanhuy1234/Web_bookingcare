using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class AppointmentStatusHistory : BaseEntity<long>
{
    public int AppointmentId { get; set; }
    public AppointmentStatus? OldStatus { get; set; }
    public AppointmentStatus NewStatus { get; set; }
    public int? ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Note { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public User? ChangedByUser { get; set; }
}
