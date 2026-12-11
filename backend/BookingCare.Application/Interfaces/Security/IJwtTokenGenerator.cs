using BookingCare.Application.DTOs.Auth.Responses;
namespace BookingCare.Application.Interfaces.Security;
public sealed record GeneratedAccessToken(string Token, DateTime ExpiresAt);
public interface IJwtTokenGenerator
{
    GeneratedAccessToken Generate(CurrentUserDto user, Guid sessionId, DateTime utcNow);
}
