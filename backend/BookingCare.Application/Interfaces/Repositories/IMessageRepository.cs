using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IMessageRepository : IAddRepository<Message>, IUpdateRepository<Message>
{
    Task<Message?> GetChatMessageAsync(long conversationId,long id,bool tracking=false,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Chat.MessageRecord?> GetChatRecordAsync(long conversationId,long id,CancellationToken ct=default);
    Task<CursorPagedResult<BookingCare.Application.DTOs.Chat.MessageRecord>> GetChatPageAsync(long conversationId,long? before,long? after,int pageSize,CancellationToken ct=default);
    Task<Message?> GetByIdAsync(long id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<CursorPagedResult<Message>> GetByConversationIdAsync(long conversationId, int pageSize = 30, CancellationToken cancellationToken = default);
    Task<CursorPagedResult<Message>> GetLatestMessagesAsync(long conversationId, int pageSize = 30, CancellationToken cancellationToken = default);
    Task<CursorPagedResult<Message>> GetMessagesBeforeIdAsync(long conversationId, long beforeId, int pageSize = 30, CancellationToken cancellationToken = default);
    Task<Message?> GetByClientMessageIdAsync(int senderId, Guid clientMessageId, bool tracking = false, CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(long conversationId, int userId, CancellationToken cancellationToken = default);
}
