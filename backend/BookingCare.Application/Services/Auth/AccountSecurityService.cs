using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Constants;
using System.Net;
using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Validators.Auth;
using BookingCare.Domain.Entities;

namespace BookingCare.Application.Services.Auth;

public sealed class AccountSecurityService(IUserRepository users, IPasswordResetTokenRepository resetTokens,
    IAuthSecurityStore store, IUnitOfWork unit, IPasswordHasher passwords, ISecureTokenGenerator secureTokens,
    IEmailSender email, ICurrentUserService current, AuthSettings settings,
    TimeProvider clock, ForgotPasswordRequestValidator forgotValidator, ResetPasswordRequestValidator resetValidator,
    ChangePasswordRequestValidator changeValidator, IAuditLogWriter? audit=null) : IAccountSecurityService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private string Link(string path, string query) => settings.FrontendBaseUrl.TrimEnd('/') + path + "?" + query;
    private Task<bool> SendLinkAsync(User user, string subject, string link, CancellationToken cancellationToken) =>
        email.SendAsync(user.Email, subject, $"<h1>BookingCare</h1><p>{WebUtility.HtmlEncode(subject)}</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">Tiếp tục</a></p><p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>", cancellationToken);

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        forgotValidator.Validate(request);
        var hint = await users.GetByNormalizedEmailAsync(AuthValidation.NormalizeEmail(request.Email), cancellationToken: cancellationToken);
        if (hint is null || !hint.IsActive) return;
        await unit.BeginTransactionAsync(cancellationToken: cancellationToken);
        await store.LockUserAsync(hint.Id, cancellationToken);
        var user = await users.GetByIdAsync(hint.Id, cancellationToken: cancellationToken);
        if (user is null || !user.IsActive) return;
        var raw = secureTokens.Generate();
        var now = Now;
        await store.RevokeResetTokensAsync(user.Id, now, cancellationToken: cancellationToken);
        await resetTokens.AddAsync(new PasswordResetToken { UserId = user.Id, TokenHash = secureTokens.Hash(raw),
            ExpiresAt = now.AddMinutes(settings.PasswordResetExpirationMinutes) }, cancellationToken);
        audit?.Stage(new(AuditActions.PasswordResetRequested,"Authentication",Anonymous:true));
        await unit.SaveChangesAsync(cancellationToken);
        await unit.CommitTransactionAsync(cancellationToken);
        await SendLinkAsync(user, "Đặt lại mật khẩu", Link("/reset-password",
            $"email={Uri.EscapeDataString(user.Email)}&token={Uri.EscapeDataString(raw)}"), cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        resetValidator.Validate(request);
        var hint = await users.GetByNormalizedEmailAsync(AuthValidation.NormalizeEmail(request.Email), cancellationToken: cancellationToken);
        if (hint is null) throw new ValidationException("Liên kết không hợp lệ hoặc đã hết hạn.");
        await unit.BeginTransactionAsync(cancellationToken: cancellationToken);
        await store.LockUserAsync(hint.Id, cancellationToken);
        var user = await users.GetByIdAsync(hint.Id, tracking: true, cancellationToken: cancellationToken);
        var token = await resetTokens.GetByTokenHashAsync(secureTokens.Hash(request.Token), tracking: true, cancellationToken: cancellationToken);
        var now = Now;
        if (user is null || !user.IsActive || token is null || token.UserId != user.Id ||
            token.ExpiresAt <= now || token.UsedAt is not null || token.RevokedAt is not null)
            throw new ValidationException("Liên kết không hợp lệ hoặc đã hết hạn.");
        user.PasswordHash = passwords.Hash(user, request.NewPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        token.UsedAt = now;
        audit?.Stage(new(AuditActions.PasswordResetCompleted,"Authentication",user.Id.ToString(),ActorUserId:user.Id));
        await store.RevokeResetTokensAsync(user.Id, now, token.Id, cancellationToken);
        await store.RevokeUserSessionsAsync(user.Id, now, cancellationToken);
        await unit.SaveChangesAsync(cancellationToken);
        await unit.CommitTransactionAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        changeValidator.Validate(request);
        var userId = current.UserId ?? throw new UnauthorizedException();
        await unit.BeginTransactionAsync(cancellationToken: cancellationToken);
        await store.LockUserAsync(userId, cancellationToken);
        var user = await users.GetByIdAsync(userId, tracking: true, cancellationToken: cancellationToken);
        if (!AuthUser.Eligible(user, Now)) throw new UnauthorizedException();
        if (passwords.Verify(user!, request.CurrentPassword) == PasswordCheck.Failed)
            throw new ValidationException("Mật khẩu hiện tại không đúng.");
        user!.PasswordHash = passwords.Hash(user, request.NewPassword);
        audit?.Stage(new(AuditActions.PasswordChanged,"Authentication",userId.ToString(),ActorUserId:userId));
        await store.RevokeResetTokensAsync(userId, Now, cancellationToken: cancellationToken);
        await store.RevokeUserSessionsAsync(userId, Now, cancellationToken);
        await unit.SaveChangesAsync(cancellationToken);
        await unit.CommitTransactionAsync(cancellationToken);
    }
}
