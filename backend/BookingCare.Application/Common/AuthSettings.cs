namespace BookingCare.Application.Common;

public class AuthSettings
{
    public int RefreshTokenExpirationDays { get; set; } = 7;
    public int SessionMaximumDays { get; set; } = 30;
    public int PasswordResetExpirationMinutes { get; set; } = 15;
    public int MinimumPasswordLength { get; set; } = 15;
    public int MaximumPasswordLength { get; set; } = 128;
    public int MaximumFailedLoginAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
}
