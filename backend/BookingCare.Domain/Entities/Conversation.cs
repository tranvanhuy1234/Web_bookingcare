using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class Conversation : BaseEntity<long>
{
    public ConversationType Type { get; set; }
    public int? AppointmentId { get; set; }
    public int CreatedByUserId { get; set; }
    public string? Title { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public Appointment? Appointment { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public ICollection<ConversationMember> Members { get; set; } = new List<ConversationMember>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
