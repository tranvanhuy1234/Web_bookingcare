namespace BookingCare.Application.Interfaces.Email;
public enum NotificationEmailResult { Accepted,TransientFailure,PermanentFailure,Unknown }
public interface IEmailSender
{
    async Task<NotificationEmailResult> SendNotificationAsync(string recipient,string subject,string html,string plain,CancellationToken ct=default) =>
        await SendAsync(recipient,subject,html,ct)?NotificationEmailResult.Accepted:NotificationEmailResult.Unknown;
    Task<bool> SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
