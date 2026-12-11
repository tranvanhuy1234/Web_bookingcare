using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class DoctorSchedule : AuditableEntity<int>
{
    public int DoctorId { get; set; }
    public DateOnly WorkDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Note { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public Doctor Doctor { get; set; } = null!;
    public ICollection<TimeSlot> TimeSlots { get; set; } = new List<TimeSlot>();
}
