using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IConversationRepository : IAddRepository<Conversation>, IUpdateRepository<Conversation>
{
    Task<BookingCare.Application.DTOs.Chat.ChatUserScope?> GetChatScopeAsync(int userId,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Chat.ChatAppointment?> GetChatAppointmentAsync(int id,CancellationToken ct=default);
    Task<Conversation?> GetForChatAsync(long id,bool tracking=false,CancellationToken ct=default);
    Task LockAsync(long id,CancellationToken ct=default);
    Task<PagedResult<BookingCare.Application.DTOs.Chat.ConversationCard>> SearchChatAsync(BookingCare.Application.DTOs.Chat.ChatUserScope user,ConversationQueryParams query,CancellationToken ct=default);
    Task<BookingCare.Application.DTOs.Chat.ConversationCard?> GetChatCardAsync(BookingCare.Application.DTOs.Chat.ChatUserScope user,long id,CancellationToken ct=default);
    Task<int> CountChatUnreadAsync(BookingCare.Application.DTOs.Chat.ChatUserScope user,CancellationToken ct=default);
    Task<IReadOnlyList<long>> RelatedChatIdsAsync(BookingCare.Application.DTOs.Chat.ChatUserScope user,int limit,CancellationToken ct=default);
    Task<Conversation?> GetByIdAsync(long id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<Conversation?> GetByAppointmentIdAsync(int appointmentId, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<Conversation>> GetByUserIdAsync(int userId, PaginationParams pagination, bool activeMembersOnly = true, bool? isArchived = false, CancellationToken cancellationToken = default);
    Task<bool> IsMemberAsync(long conversationId, int userId, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ConversationMemberSummary>> GetMembersAsync(long conversationId, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task AddMemberAsync(ConversationMember member, CancellationToken cancellationToken = default);
}
