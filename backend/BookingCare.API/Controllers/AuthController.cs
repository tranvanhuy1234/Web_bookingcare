using BookingCare.API.Extensions;
using BookingCare.API.Security;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Auth.Requests;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BookingCare.API.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
[EnableRateLimiting("auth")]
[ServiceFilter(typeof(AccountRateFilter))]
[RequestSizeLimit(16 * 1024)]
public sealed class AuthController(IAuthService auth, ITokenService tokens, IAccountSecurityService account,
    RefreshTokenCookieManager cookies, ICurrentUserService current) : ControllerBase
{
    [HttpGet("csrf"), AllowAnonymous]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery) =>
        Ok(new { requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("register"), AllowAnonymous]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest request, CancellationToken cancellationToken) =>
        Created("/api/auth/me", await auth.RegisterAsync(request, cancellationToken));

    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.LoginAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        cookies.Set(HttpContext, result.RefreshToken, result.RefreshExpiresAt);
        return Ok(result.Response);
    }
    [HttpPost("refresh"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        var result = await tokens.RefreshAsync(cookies.Read(Request) ?? "", cancellationToken);
        cookies.Set(HttpContext, result.RefreshToken, result.RefreshExpiresAt);
        return Ok(result.Response);
    }
    [HttpPost("logout"), AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await tokens.LogoutAsync(cookies.Read(Request), cancellationToken);
        cookies.Clear(HttpContext);
        return NoContent();
    }
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        await tokens.LogoutAllAsync(cancellationToken);
        cookies.Clear(HttpContext);
        return NoContent();
    }
    [HttpPost("forgot-password"), AllowAnonymous]
    public async Task<ActionResult<MessageResponse>> Forgot(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await account.ForgotPasswordAsync(request, cancellationToken);
        return Ok(new MessageResponse("Nếu tài khoản phù hợp và dịch vụ Email khả dụng, hướng dẫn khôi phục sẽ được gửi. Nếu chưa nhận được, vui lòng thử lại sau."));
    }
    [HttpPost("reset-password"), AllowAnonymous]
    public async Task<IActionResult> Reset(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await account.ResetPasswordAsync(request, cancellationToken);
        cookies.Clear(HttpContext);
        return NoContent();
    }
    [HttpPost("change-password")]
    public async Task<IActionResult> Change(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await account.ChangePasswordAsync(request, cancellationToken);
        cookies.Clear(HttpContext);
        return NoContent();
    }
    [HttpGet("me")]
    public Task<CurrentUserDto> Me(CancellationToken cancellationToken) => auth.GetCurrentUserAsync(cancellationToken);
    [HttpGet("sessions")]
    public Task<IReadOnlyList<SessionDto>> Sessions(CancellationToken cancellationToken) => tokens.GetSessionsAsync(cancellationToken);
    [HttpDelete("sessions/{sessionId:guid}")]
    public async Task<IActionResult> Revoke(Guid sessionId, CancellationToken cancellationToken)
    {
        await tokens.RevokeSessionAsync(sessionId, cancellationToken);
        if (current.SessionId == sessionId) cookies.Clear(HttpContext);
        return NoContent();
    }
}
