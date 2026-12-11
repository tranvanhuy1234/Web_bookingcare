using System.Threading.RateLimiting;
using System.Security.Cryptography;
using System.Text;
using BookingCare.Application.DTOs.Auth.Requests;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;

namespace BookingCare.API.Extensions;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddBookingRateLimiting(this IServiceCollection services, IConfiguration config)
    {
        var permit = config.GetValue("RateLimiting:PermitLimit", 20);
        var accountPermit = config.GetValue("RateLimiting:AccountPermitLimit", 10);
        var seconds = config.GetValue("RateLimiting:WindowSeconds", 60);
        if (permit is < 1 or > 10000 || accountPermit is < 1 or > 10000 || seconds is < 1 or > 3600)
            throw new InvalidOperationException("Invalid rate limiting configuration.");
        services.AddSingleton(new AccountRateFilter(accountPermit, seconds));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddPolicy("chat-upload",context=>RateLimitPartition.GetConcurrencyLimiter("chat-upload-global",
                _=>new ConcurrencyLimiterOptions{PermitLimit=2,QueueLimit=0}));
            options.AddPolicy("chat",context=>RateLimitPartition.GetSlidingWindowLimiter(
                "chat:"+(context.User.FindFirst("sub")?.Value??context.Connection.RemoteIpAddress?.ToString()??"unknown"),
                _=>new SlidingWindowRateLimiterOptions{PermitLimit=120,Window=TimeSpan.FromMinutes(1),SegmentsPerWindow=6,QueueLimit=0}));
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                (context.Connection.RemoteIpAddress?.ToString() ?? "unknown") + ":" + context.GetEndpoint()?.DisplayName,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permit, Window = TimeSpan.FromSeconds(seconds), QueueLimit = 0 }));
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = 429;
                context.HttpContext.Response.Headers.RetryAfter = seconds.ToString();
                await context.HttpContext.Response.WriteAsJsonAsync(new { type = "about:blank", title = "RateLimited", status = 429, errorCode = "RateLimited", detail = "Quá nhiều yêu cầu. Vui lòng thử lại sau." }, token);
            };
        });
        return services;
    }
}
public sealed class AccountRateFilter(int permit, int seconds) : IAsyncActionFilter, IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(
        key => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        { PermitLimit = permit, Window = TimeSpan.FromSeconds(seconds), QueueLimit = 0 }));
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var email = context.ActionArguments.Values.Select(value => value switch
        {
            LoginRequest r => r.Email, RegisterRequest r => r.Email, ForgotPasswordRequest r => r.Email,
            ResetPasswordRequest r => r.Email, _ => null
        }).FirstOrDefault(value => value is not null);
        if (email is not null)
        {
            var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(BookingCare.Application.Validators.Auth.AuthValidation.NormalizeEmail(email))));
            using var lease = await _limiter.AcquireAsync(key, cancellationToken: context.HttpContext.RequestAborted);
            if (!lease.IsAcquired)
            {
                context.HttpContext.Response.Headers.RetryAfter = seconds.ToString();
                context.Result = new ObjectResult(new ProblemDetails { Status = 429, Title = "RateLimited", Detail = "Quá nhiều yêu cầu. Vui lòng thử lại sau." }) { StatusCode = 429 };
                return;
            }
        }
        await next();
    }
    public void Dispose() => _limiter.Dispose();
}
