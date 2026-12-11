using Microsoft.AspNetCore.Antiforgery;
namespace BookingCare.API.Extensions;
public static class CorsExtensions
{
    public static IServiceCollection AddBookingCors(this IServiceCollection services, IConfiguration config, bool development)
    {
        var origins = config.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"];
        if (origins.Length == 0 || origins.Any(x => !Uri.TryCreate(x, UriKind.Absolute, out var uri) || uri.GetLeftPart(UriPartial.Authority) != x ||
            (!development && uri.Scheme != "https"))) throw new InvalidOperationException("AllowedOrigins phải là origin cụ thể và dùng HTTPS trong production.");
        services.AddCors(o => o.AddPolicy("Frontend", p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithExposedHeaders("WWW-Authenticate", "Retry-After")));
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "BookingCare.Csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.Path = "/api/auth";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });
        return services;
    }

    public static async Task CheckAuthCsrfAsync(HttpContext context, RequestDelegate next, IConfiguration config, IWebHostEnvironment env, IAntiforgery antiforgery)
    {
        if (context.Request.Path.StartsWithSegments("/api/auth") && context.Request.Method is not ("GET" or "HEAD" or "OPTIONS"))
        {
            var origin = context.Request.Headers.Origin.ToString();
            var allowed = config.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
            var sameBackend = env.IsDevelopment() && origin == $"{context.Request.Scheme}://{context.Request.Host}";
            if (!allowed.Contains(origin, StringComparer.Ordinal) && !sameBackend)
            { await Reject(context); return; }
            try { await antiforgery.ValidateRequestAsync(context); }
            catch (AntiforgeryValidationException) { await Reject(context); return; }
        }
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (context.Request.Path.StartsWithSegments("/api/auth")) context.Response.Headers.CacheControl = "no-store";
        await next(context);
    }
    private static Task Reject(HttpContext context)
    {
        context.Response.StatusCode = 403;
        return context.Response.WriteAsJsonAsync(new { type = "about:blank", title = "CSRF", status = 403, errorCode = "CsrfRejected", detail = "Yêu cầu không hợp lệ. Hãy tải lại trang." });
    }
}
