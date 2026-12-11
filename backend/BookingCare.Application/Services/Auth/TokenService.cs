using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Constants;
using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace BookingCare.Application.Services.Auth;

public sealed class TokenService(IUserRepository users, IRefreshTokenRepository tokens, IAuthSecurityStore store,
    IUnitOfWork unit, ISecureTokenGenerator secureTokens, IJwtTokenGenerator jwt,
    ICurrentUserService current, AuthSettings settings, TimeProvider clock, ILogger<TokenService> logger, IAuditLogWriter? audit=null) : ITokenService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    public async Task<TokenResult> CreateSessionAsync(User user, string? ipAddress, string? userAgent, CancellationToken cancellationToken = default)
    {
        if (!unit.HasActiveTransaction) throw new InvalidOperationException("Tạo phiên cần user lock và transaction của Login.");
        var now = Now;
        var raw = secureTokens.Generate();
        var family = Guid.NewGuid();
        var expires = now.AddDays(Math.Min(settings.RefreshTokenExpirationDays, settings.SessionMaximumDays));
        await tokens.AddAsync(new RefreshToken { UserId = user.Id, TokenHash = secureTokens.Hash(raw),
            TokenFamilyId = family, ExpiresAt = expires, IpAddress = ipAddress is { Length: <=45 } ? ipAddress : null,
            UserAgent = userAgent is null ? null : userAgent[..Math.Min(500, userAgent.Length)] }, cancellationToken);
        await unit.SaveChangesAsync(cancellationToken);
        return Result(user, family, raw, expires, now);
    }

    private TokenResult Result(User user, Guid family, string raw, DateTime expires, DateTime now)
    {
        var dto = AuthUser.Dto(user);
        var access = jwt.Generate(dto, family, now);
        return new TokenResult(new AuthResponse(access.Token, access.ExpiresAt, dto), raw, expires);
    }

    public async Task<TokenResult> RefreshAsync(string token, CancellationToken cancellationToken = default)
    {
        if (token is null || !System.Text.RegularExpressions.Regex.IsMatch(token, "^[A-Za-z0-9_-]{43}$")) throw new UnauthorizedException();
        var hash = secureTokens.Hash(token);
        var hint = await tokens.GetByTokenHashAsync(hash, cancellationToken: cancellationToken) ?? throw new UnauthorizedException();
        await unit.BeginTransactionAsync(cancellationToken: cancellationToken);
        await store.LockUserAsync(hint.UserId, cancellationToken);
        var old = await tokens.GetByTokenHashAsync(hash, tracking: true, cancellationToken: cancellationToken) ?? throw new UnauthorizedException();
        var now = Now;
        if (old.ReplacedByTokenId is not null)
        {
            await store.RevokeFamilyAsync(old.UserId, old.TokenFamilyId, now, cancellationToken);
            audit?.Stage(new(AuditActions.TokenReplay,"Authentication",IsSuccess:false,Anonymous:true));
            await unit.CommitTransactionAsync(cancellationToken);
            logger.LogWarning("Authentication security event: RefreshReplay; session family revoked.");
            throw new UnauthorizedException("Phiên không còn hợp lệ. Vui lòng đăng nhập lại.", "RefreshReplay");
        }
        var user = await users.GetWithRolesAsync(old.UserId, cancellationToken: cancellationToken);
        var state = await store.GetSessionStateAsync(old.UserId, old.TokenFamilyId, now, cancellationToken);
        if (old.RevokedAt is not null || old.ExpiresAt <= now || !AuthUser.Eligible(user, now) ||
            state is null || !state.IsActive || state.StartedAt.AddDays(settings.SessionMaximumDays) <= now)
            throw new UnauthorizedException();

        var raw = secureTokens.Generate();
        var expires = new[] { now.AddDays(settings.RefreshTokenExpirationDays), state.StartedAt.AddDays(settings.SessionMaximumDays) }.Min();
        audit?.Stage(new(AuditActions.RefreshSucceeded,"Authentication",old.UserId.ToString(),ActorUserId:old.UserId));
        var replacement = new RefreshToken { UserId = old.UserId, TokenFamilyId = old.TokenFamilyId,
            TokenHash = secureTokens.Hash(raw), ExpiresAt = expires, IpAddress = old.IpAddress, UserAgent = old.UserAgent };
        old.RevokedAt = now;
        await tokens.AddAsync(replacement, cancellationToken);
        await unit.SaveChangesAsync(cancellationToken);
        old.ReplacedByTokenId = replacement.Id;
        await unit.SaveChangesAsync(cancellationToken);
        await unit.CommitTransactionAsync(cancellationToken);
        return Result(user!, old.TokenFamilyId, raw, expires, now);
    }

    public async Task<CurrentUserDto?> ValidateSessionAsync(int userId, Guid familyId, CancellationToken cancellationToken = default)
    {
        var now = Now;
        var user = await users.GetWithRolesAsync(userId, cancellationToken: cancellationToken);
        if (!AuthUser.Eligible(user, now)) return null;
        var state = await store.GetSessionStateAsync(userId, familyId, now, cancellationToken);
        return state is not null && state.IsActive && state.StartedAt.AddDays(settings.SessionMaximumDays) > now ? AuthUser.Dto(user!) : null;
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        int? userId = current.IsAuthenticated ? current.UserId : null;
        Guid? family = current.IsAuthenticated ? current.SessionId : null;
        if ((!userId.HasValue || !family.HasValue) && refreshToken is { Length: 43 })
        {
            var token = await tokens.GetByTokenHashAsync(secureTokens.Hash(refreshToken), cancellationToken: cancellationToken);
            userId = token?.UserId;
            family = token?.TokenFamilyId;
        }
        if (!userId.HasValue || !family.HasValue) return;
        await RevokeAsync(userId.Value, family, cancellationToken,AuditActions.Logout);
    }
    public Task LogoutAllAsync(CancellationToken cancellationToken = default) =>
        RevokeAsync(current.UserId ?? throw new UnauthorizedException(), null, cancellationToken,AuditActions.LogoutAll);
    private async Task RevokeAsync(int userId, Guid? family, CancellationToken cancellationToken,string action=AuditActions.SessionRevoked)
    {
        await unit.BeginTransactionAsync(cancellationToken: cancellationToken);
        await store.LockUserAsync(userId, cancellationToken);
        if (family.HasValue) await store.RevokeFamilyAsync(userId, family.Value, Now, cancellationToken);
        else await store.RevokeUserSessionsAsync(userId, Now, cancellationToken);
        audit?.Stage(new(action,"Authentication",userId.ToString(),ActorUserId:userId));
        await unit.CommitTransactionAsync(cancellationToken);
    }
    public Task<IReadOnlyList<SessionDto>> GetSessionsAsync(CancellationToken cancellationToken = default) =>
        store.GetSessionsAsync(current.UserId ?? throw new UnauthorizedException(), current.SessionId ?? throw new UnauthorizedException(), Now, cancellationToken);
    public async Task RevokeSessionAsync(Guid familyId, CancellationToken cancellationToken = default)
    {
        var userId = current.UserId ?? throw new UnauthorizedException();
        var session = await store.GetSessionStateAsync(userId, familyId, Now, cancellationToken);
        if (session is null) throw new NotFoundException();
        await RevokeAsync(userId, familyId, cancellationToken);
    }
}
