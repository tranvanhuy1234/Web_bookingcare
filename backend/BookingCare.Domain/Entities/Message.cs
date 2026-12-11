using BookingCare.Domain.Common;
using BookingCare.Domain.Enums;

namespace BookingCare.Domain.Entities;

public sealed class Message : BaseEntity<long>
{
    public long ConversationId { get; set; }
    public int SenderId { get; set; }
    public Guid ClientMessageId { get; set; }
    public MessageType MessageType { get; set; }
    public string? Content { get; set; }
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
    public long? AttachmentSize { get; set; }
    public string? AttachmentContentType { get; set; }
    public long? ReplyToMessageId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public User Sender { get; set; } = null!;
    public ConversationMember SenderMembership { get; set; } = null!;
    public Message? ReplyToMessage { get; set; }
    public ICollection<ConversationMember> ReadByMembers { get; set; } = new List<ConversationMember>();
    public ICollection<Message> Replies { get; set; } = new List<Message>();
}
