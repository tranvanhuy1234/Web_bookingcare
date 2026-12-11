using System.Text;
using BookingCare.API.Security;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Infrastructure.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
namespace BookingCare.API.Extensions;
public static class AuthenticationExtensions
{
    public static IServiceCollection AddBookingAuthentication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<AuthenticationSessionValidator>();
        services.AddScoped<RefreshTokenCookieManager>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<IOptions<JwtOptions>>((options, settings) =>
        {
            var jwt = settings.Value;
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = jwt.Issuer, ValidateAudience = true, ValidAudience = jwt.Audience,
                ValidateLifetime = true, RequireExpirationTime = true, ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256], ClockSkew = TimeSpan.FromSeconds(jwt.ClockSkewSeconds),
                NameClaimType = "name", RoleClaimType = "role"
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    if(BookingCare.API.Realtime.NotificationHubSecurityMiddleware.IsHubTransport(context.Request.Path) &&
                        context.HttpContext.Items.TryGetValue(BookingCare.API.Realtime.NotificationHubSecurityMiddleware.TokenItem,out var token))
                        context.Token=token as string;
                    return Task.CompletedTask;
                },
                OnTokenValidated = context => context.HttpContext.RequestServices.GetRequiredService<AuthenticationSessionValidator>().ValidateAsync(context),
                OnAuthenticationFailed = context => { context.NoResult(); return Task.CompletedTask; },
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = 401;
                    context.Response.Headers.WWWAuthenticate = "Bearer";
                    await context.Response.WriteAsJsonAsync(new { type = "about:blank", title = "Unauthorized", status = 401, detail = "Phiên không còn hợp lệ.", errorCode = "Unauthorized" });
                },
                OnForbidden = async context =>
                {
                    context.Response.StatusCode = 403;
                    await context.Response.WriteAsJsonAsync(new { type = "about:blank", title = "Forbidden", status = 403, detail = "Bạn không có quyền truy cập.", errorCode = "Forbidden" });
                }
            };
        });
        return services;
    }
}
