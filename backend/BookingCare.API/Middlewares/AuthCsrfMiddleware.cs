using BookingCare.API.Extensions;
using Microsoft.AspNetCore.Antiforgery;
namespace BookingCare.API.Middlewares;
public sealed class AuthCsrfMiddleware(RequestDelegate next, IConfiguration configuration, IWebHostEnvironment environment)
{
    public Task InvokeAsync(HttpContext context, IAntiforgery antiforgery) =>
        CorsExtensions.CheckAuthCsrfAsync(context, next, configuration, environment, antiforgery);
}
