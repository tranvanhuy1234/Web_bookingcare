using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class TimeSlot : AuditableEntity<int>
{
    public int DoctorScheduleId { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsBlocked { get; set; }
    public string? BlockReason { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public DoctorSchedule DoctorSchedule { get; set; } = null!;
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
