using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class Review : SoftDeletableEntity<int>
{
    public int AppointmentId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public string? DoctorReply { get; set; }
    public DateTime? RepliedAt { get; set; }
    public ReviewModerationStatus ModerationStatus { get; set; }
    public int? ModeratedByUserId { get; set; }
    public DateTime? ModeratedAt { get; set; }
    public string? ModerationReason { get; set; }
    public Appointment Appointment { get; set; } = null!;
    public User? ModeratedByUser { get; set; }
}
