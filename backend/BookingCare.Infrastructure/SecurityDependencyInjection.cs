using BookingCare.Application.Common;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Infrastructure.Email;
using BookingCare.Infrastructure.Options;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BookingCare.Infrastructure;

public static class SecurityDependencyInjection
{
    public static IServiceCollection AddAuthInfrastructure(this IServiceCollection services, IConfiguration configuration, bool development)
    {
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection("Jwt"))
            .Validate(o => System.Text.Encoding.UTF8.GetByteCount(o.SecretKey) >= 64 && o.SecretKey.Distinct().Count() >= 16 &&
                !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience) &&
                o.AccessTokenExpirationMinutes is > 0 and <= 15 && o.ClockSkewSeconds is >= 0 and <= 30,
                "Jwt requires a random secret of at least 64 bytes and valid issuer/audience/lifetimes.").ValidateOnStart();
        services.AddOptions<Options.AuthenticationOptions>().Bind(configuration.GetSection("Authentication"))
            .Configure(o => o.FrontendBaseUrl = configuration["Frontend:BaseUrl"] ?? o.FrontendBaseUrl)
            .Validate(o => o.RefreshTokenExpirationDays is > 0 and <= 7 && o.SessionMaximumDays is > 0 and <= 30 &&
                o.PasswordResetExpirationMinutes is > 0 and <= 15 &&
                o.MinimumPasswordLength >= 15 && o.MaximumPasswordLength <= 128 && o.MaximumPasswordLength >= o.MinimumPasswordLength &&
                o.MaximumFailedLoginAttempts is > 0 and <= 10 && o.LockoutMinutes > 0 &&
                Uri.TryCreate(o.FrontendBaseUrl, UriKind.Absolute, out var url) && (url.Scheme == "https" || development && url.Scheme == "http"),
                "Invalid authentication lifetimes/password policy/frontend URL.").ValidateOnStart();
        // SMTP is optional at startup; sender validates safely when password recovery is requested.
        services.Configure<EmailOptions>(configuration.GetSection("Email"));
        services.AddSingleton<AuthSettings>(provider => provider.GetRequiredService<IOptions<Options.AuthenticationOptions>>().Value);
        services.AddSingleton(TimeProvider.System);
        // Key ring ngoài workspace, giữ qua restart. Windows dùng DPAPI để bảo vệ key at rest.
        var keyPath = configuration["DataProtection:KeyPath"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BookingCare", "Keys");
        if (string.IsNullOrWhiteSpace(keyPath)) throw new InvalidOperationException("Data Protection key path required.");
        var protection = services.AddDataProtection().SetApplicationName("BookingCare")
            .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
        if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi();
        else if (!development) throw new InvalidOperationException("Configure protected Data Protection key storage before deploying on this platform.");
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ISecureTokenGenerator, SecureTokenGenerator>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IAuthSecurityStore, AuthSecurityStore>();
        return services;
    }
}
