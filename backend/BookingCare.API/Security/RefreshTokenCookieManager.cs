namespace BookingCare.API.Security;
public sealed class RefreshTokenCookieManager(IWebHostEnvironment environment)
{
    public const string Name = "BookingCare.Refresh";
    public string? Read(HttpRequest request) => request.Cookies[Name];
    private CookieOptions Options(HttpRequest request) => new()
    {
        HttpOnly = true, Secure = !environment.IsDevelopment() || request.IsHttps, SameSite = SameSiteMode.Strict,
        Path = "/api/auth", IsEssential = true
    };
    public void Set(HttpContext context, string token, DateTime expires)
    {
        var options = Options(context.Request);
        options.Expires = new DateTimeOffset(DateTime.SpecifyKind(expires, DateTimeKind.Utc));
        context.Response.Cookies.Append(Name, token, options);
    }
    public void Clear(HttpContext context) => context.Response.Cookies.Delete(Name, Options(context.Request));
}
