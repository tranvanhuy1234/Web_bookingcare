namespace BookingCare.Infrastructure.Options;
public sealed class JwtOptions
{
    public string Issuer { get; set; } = "BookingCare";
    public string Audience { get; set; } = "BookingCare.Web";
    public string SecretKey { get; set; } = "";
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    public int ClockSkewSeconds { get; set; } = 15;
}
