using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Interfaces.Services;
public interface ITokenService
{
    Task<TokenResult> CreateSessionAsync(User user, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default);
    Task<TokenResult> RefreshAsync(string token, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task LogoutAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SessionDto>> GetSessionsAsync(CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(Guid familyId, CancellationToken cancellationToken = default);
    Task<CurrentUserDto?> ValidateSessionAsync(int userId, Guid familyId, CancellationToken cancellationToken = default);
}
