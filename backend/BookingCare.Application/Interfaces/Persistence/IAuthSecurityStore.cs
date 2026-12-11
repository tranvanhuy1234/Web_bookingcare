using BookingCare.Application.DTOs.Auth.Responses;
namespace BookingCare.Application.Interfaces.Persistence;
public sealed record SessionState(DateTime StartedAt, DateTime ExpiresAt, bool IsActive);
public interface IAuthSecurityStore
{
    bool IsUniqueConflict(Exception exception);
    Task LockUserAsync(int userId, CancellationToken cancellationToken = default);
    Task RevokeUserSessionsAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task RevokeFamilyAsync(int userId, Guid familyId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task RevokeResetTokensAsync(int userId, DateTime utcNow, long? exceptId = null, CancellationToken cancellationToken = default);
    Task<SessionState?> GetSessionStateAsync(int userId, Guid familyId, DateTime utcNow, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SessionDto>> GetSessionsAsync(int userId, Guid currentFamily, DateTime utcNow, CancellationToken cancellationToken = default);
}
