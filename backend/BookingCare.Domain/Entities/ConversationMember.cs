using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class ConversationMember
{
    public long ConversationId { get; set; }
    public int UserId { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
    public long? LastReadMessageId { get; set; }
    public bool IsMuted { get; set; }
    public bool IsArchived { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public User User { get; set; } = null!;
    public Message? LastReadMessage { get; set; }
    public ICollection<Message> SentMessages { get; set; } = new List<Message>();
}
