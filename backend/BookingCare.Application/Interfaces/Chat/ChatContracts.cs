using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Chat;
public interface IChatAuthorizationService
{
    Task<ChatUserScope> CurrentAsync(CancellationToken ct=default);
    Task<ChatAppointment> AppointmentAsync(int id,bool write,CancellationToken ct=default);
    Task<ChatState> ConversationAsync(long id,bool write=false,bool tracking=false,CancellationToken ct=default,int? trustedUserId=null);
}
public interface IConversationService
{
    Task<ConversationEligibilityDto> GetEligibilityAsync(int appointmentId,CancellationToken ct=default);
    Task<ConversationCreatedResult> CreateOrGetAsync(int appointmentId,CancellationToken ct=default);
    Task<PagedResult<ConversationDto>> GetMyConversationsAsync(ConversationQueryParams query,CancellationToken ct=default);
    Task<ConversationDetailDto> GetConversationByIdAsync(long id,CancellationToken ct=default);
    Task SetPreferenceAsync(long id,string action,CancellationToken ct=default);
    Task<ChatUnreadCountDto> GetUnreadCountAsync(CancellationToken ct=default);
}
public interface IMessageService
{
    Task<MessageCreatedResult> SendMessageAsync(long id,SendMessageRequest request,CancellationToken ct=default);
    Task<MessageCreatedResult> SendAttachmentAsync(long id,Guid clientMessageId,string? replyToId,ChatUpload upload,CancellationToken ct=default);
    Task<CursorPagedResult<MessageDto>> GetMessagesAsync(long id,MessageQueryParams query,CancellationToken ct=default);
    Task<MessageDto> GetMessageByIdAsync(long id,long messageId,CancellationToken ct=default);
    Task<MessageDto> UpdateMessageAsync(long id,long messageId,UpdateMessageRequest request,CancellationToken ct=default);
    Task DeleteMessageAsync(long id,long messageId,string expectedVersion,CancellationToken ct=default);
    Task MarkAsReadAsync(long id,string lastReadMessageId,CancellationToken ct=default);
    Task<ChatDownload> GetAttachmentAsync(long id,long messageId,CancellationToken ct=default);
}
public interface IChatRealtimeSender
{
    Task PublishAsync(ChatSignal signal,CancellationToken ct=default);
    Task<IReadOnlyList<PresenceDto>> PresenceAsync(long conversationId,CancellationToken ct=default);
}
public interface IChatAttachmentValidator { Task<ValidatedChatFile> ValidateAsync(ChatUpload upload,CancellationToken ct=default); }
public interface IChatFileStorageService
{
    Task<StoredChatFile> SaveAsync(long conversationId,ValidatedChatFile file,CancellationToken ct=default);
    Task<Stream> OpenReadAsync(string reference,CancellationToken ct=default);
    Task<bool> ExistsAsync(string reference,CancellationToken ct=default);
    Task DeleteAsync(string reference,CancellationToken ct=default);
}
public interface IChatNotificationHandler { Task HandleAsync(ChatNotice notice,CancellationToken ct=default); }
public interface IChatPersistenceErrors { string? ConflictCode(Exception e); }
