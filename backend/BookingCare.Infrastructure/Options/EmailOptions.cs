namespace BookingCare.Infrastructure.Options;
public sealed class EmailOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string SenderEmail { get; set; } = "no-reply@bookingcare.local";
    public string SenderName { get; set; } = "BookingCare";
    public bool EnableSsl { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 10;
}
