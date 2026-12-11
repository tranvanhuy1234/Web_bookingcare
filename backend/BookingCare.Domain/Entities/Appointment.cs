using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class Appointment : AuditableEntity<int>
{
    public string AppointmentCode { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public int SpecialtyId { get; set; }
    public int TimeSlotId { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? Reason { get; set; }
    public decimal ConsultationFee { get; set; }
    public string? CancellationReason { get; set; }
    public int? RescheduledFromId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
    public DoctorSpecialty DoctorSpecialty { get; set; } = null!;
    public TimeSlot TimeSlot { get; set; } = null!;
    public Appointment? RescheduledFrom { get; set; }
    public Appointment? ReplacementAppointment { get; set; }
    public ICollection<AppointmentStatusHistory> StatusHistories { get; set; } = new List<AppointmentStatusHistory>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public Review? Review { get; set; }
    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}
