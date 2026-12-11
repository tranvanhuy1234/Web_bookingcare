using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.DTOs.Chat;
public sealed record CreateConversationRequest(int AppointmentId);
public sealed record SendMessageRequest(Guid ClientMessageId,string Content,string? ReplyToMessageId);
public sealed record UpdateMessageRequest(string Content,string ExpectedVersion);
public sealed record MarkConversationReadRequest(string LastReadMessageId);
public sealed record ChatUserScope(int UserId,bool Patient,bool Doctor,bool CanConnect);
public sealed record ChatAppointment(int Id,AppointmentStatus Status,int PatientId,int PatientUserId,string PatientName,string? PatientAvatar,bool PatientEligible,
    int DoctorId,int DoctorUserId,string DoctorName,string? DoctorAvatar,bool DoctorEligible,string Code,DateOnly WorkDate);
public sealed record ChatState(Conversation Conversation,ChatAppointment Appointment,ChatUserScope User)
{
    public ConversationMember Me=>Conversation.Members.Single(m=>m.UserId==User.UserId);
    public ConversationMember Other=>Conversation.Members.Single(m=>m.UserId!=User.UserId);
    public bool CanSend=>Conversation.IsActive&&Appointment.PatientEligible&&Appointment.DoctorEligible&&
        Appointment.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.Completed;
}
public sealed record ConversationEligibilityDto(int AppointmentId,string? ExistingConversationId,bool CanCreate,bool CanRead,bool CanSend,bool IsReadOnly,string? ReasonCode);
public sealed record ConversationDto(string Id,int AppointmentId,string AppointmentCode,string ParticipantName,string? ParticipantAvatarUrl,string ParticipantRole,
    string? LastMessagePreview,MessageType? LastMessageType,DateTime? LastMessageAt,DateTime CreatedAt,int UnreadCount,bool IsMuted,bool IsArchived,bool IsReadOnly,bool CanSend);
public sealed record ConversationMemberDto(int UserId,string Name,string Role,string? AvatarUrl,string? LastReadMessageId);
public sealed record ConversationDetailDto(ConversationDto Conversation,AppointmentStatus AppointmentStatus,DateOnly WorkDate,
    IReadOnlyList<ConversationMemberDto> Members,string? MyLastReadMessageId,string? OtherLastReadMessageId,bool CanSend,bool IsReadOnly);
public sealed record ConversationCard(long Id,int AppointmentId,string AppointmentCode,string ParticipantName,string? ParticipantAvatarUrl,string ParticipantRole,
    string? Preview,MessageType? LastType,DateTime? LastMessageAt,DateTime CreatedAt,int UnreadCount,bool IsMuted,bool IsArchived,bool CanSend)
{
    public ConversationCard():this(0,0,"","",null,"",null,null,null,default,0,false,false,false){}
}
public sealed record AttachmentDto(string FileName,long FileSize,string ContentType,string DownloadEndpoint);
public sealed record MessageReplyDto(string MessageId,string SenderName,MessageType MessageType,string? ContentPreview,bool IsDeleted);
public sealed record MessageDto(string Id,string ConversationId,int SenderId,string SenderName,Guid ClientMessageId,MessageType MessageType,
    string? Content,AttachmentDto? Attachment,MessageReplyDto? ReplyTo,DateTime CreatedAt,DateTime? EditedAt,bool IsDeleted,string ExpectedVersion,bool CanEdit,bool CanDelete);
public sealed record MessageRecord(Message Message,string SenderName,MessageReplyDto? Reply);
public sealed record ChatUnreadCountDto(int UnreadCount);
public sealed record PresenceDto(int UserId,bool IsOnline);
public sealed record ConversationCreatedResult(ConversationDetailDto Conversation,bool Created);
public sealed record MessageCreatedResult(MessageDto Message,bool Created);
public sealed record ChatSignal(string Event,string ConversationId,string? MessageId=null,int? UserId=null,string? LastReadMessageId=null);
public sealed record ChatNotice(long ConversationId,long MessageId,int AppointmentId,int RecipientId);
public sealed record ChatUpload(Stream Content,string OriginalFileName,string DeclaredContentType,long Length);
public sealed record ValidatedChatFile(byte[] Content,string Name,string ContentType,string Extension,MessageType Type,string Hash);
public sealed record StoredChatFile(string Reference,string Name,string ContentType,long Size,MessageType Type,string Hash);
public sealed record ChatDownload(Stream Content,string Name,string ContentType,bool Image);
