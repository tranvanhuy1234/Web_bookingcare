namespace BookingCare.Application.Options;
public sealed class NotificationOptions
{
    // Explicit opt-in: smoke/tests must never publish or send existing database notifications.
    public bool EnableHostedWorkers { get; set; }
    public bool EnableRealtimeNotifications { get; set; } = true;
    public bool EnableReminderNotifications { get; set; } = true;
    public bool EnableEmailNotifications { get; set; }
    public int DispatchIntervalSeconds { get; set; } = 10;
    public int EmailProcessingIntervalSeconds { get; set; } = 60;
    public int BatchSize { get; set; } = 50;
    public int MaxEmailRetries { get; set; } = 3;
    public int[] ReminderHours { get; set; } = [24,2];
    public string[] AllowedEmailRecipients { get; set; } = [];
    public bool IsValid() => DispatchIntervalSeconds is >= 1 and <= 3600 && EmailProcessingIntervalSeconds is >= 1 and <= 86400 &&
        BatchSize is >= 1 and <= 100 && MaxEmailRetries is >= 0 and <= 10 && ReminderHours is { Length: > 0 and <= 8 } &&
        ReminderHours.All(h=>h is > 0 and <= 168) && ReminderHours.Distinct().Count()==ReminderHours.Length &&
        AllowedEmailRecipients is not null && AllowedEmailRecipients.Length<=100 &&
        AllowedEmailRecipients.All(a=>!string.IsNullOrWhiteSpace(a)&&System.Net.Mail.MailAddress.TryCreate(a,out var m)&&m.Address==a) &&
        (!EnableEmailNotifications || AllowedEmailRecipients.Length>0);
}
