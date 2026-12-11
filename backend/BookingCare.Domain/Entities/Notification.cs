using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class Notification : BaseEntity<long>
{
    public int UserId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int? AppointmentId { get; set; }
    public string? ReferenceType { get; set; }
    public string? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public EmailDeliveryStatus EmailStatus { get; set; }
    public DateTime? EmailSentAt { get; set; }
    public int RetryCount { get; set; }
    public string? DeduplicationKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public User User { get; set; } = null!;
    public Appointment? Appointment { get; set; }
}
