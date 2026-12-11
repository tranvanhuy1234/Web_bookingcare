using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
namespace BookingCare.Infrastructure.Email;
public sealed class SmtpEmailSender(IOptions<EmailOptions> options,ILogger<SmtpEmailSender> logger,IHostEnvironment environment):IEmailSender
{
    public async Task<bool> SendAsync(string recipient,string subject,string htmlBody,CancellationToken cancellationToken=default) =>
        await DeliverAsync(recipient,subject,htmlBody,null,cancellationToken)==NotificationEmailResult.Accepted;
    public Task<NotificationEmailResult> SendNotificationAsync(string recipient,string subject,string html,string plain,CancellationToken ct=default) =>
        DeliverAsync(recipient,subject,html,plain,ct);
    private async Task<NotificationEmailResult> DeliverAsync(string recipient,string subject,string html,string? plain,CancellationToken ct)
    {
        try
        {
            var settings=options.Value;
            if(string.IsNullOrWhiteSpace(settings.Host)||settings.Port is <=0 or >65535||settings.TimeoutSeconds is <=0 or >60||
                !MailAddress.TryCreate(settings.SenderEmail,out _)||!MailAddress.TryCreate(recipient,out _)||
                !(settings.EnableSsl||environment.IsDevelopment()&&settings.Host is "localhost" or "127.0.0.1"))
                return NotificationEmailResult.PermanentFailure;
            using var client=new SmtpClient(settings.Host,settings.Port){
                EnableSsl=settings.EnableSsl,Timeout=settings.TimeoutSeconds*1000,
                Credentials=string.IsNullOrEmpty(settings.Username)?CredentialCache.DefaultNetworkCredentials:new NetworkCredential(settings.Username,settings.Password)};
            using var message=new MailMessage{From=new MailAddress(settings.SenderEmail,settings.SenderName),Subject=subject,Body=plain??html,IsBodyHtml=plain is null};
            message.To.Add(recipient);
            if(plain is not null)
            {
                message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(plain,null,MediaTypeNames.Text.Plain));
                message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html,null,MediaTypeNames.Text.Html));
            }
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));
            await client.SendMailAsync(message,timeout.Token);
            return NotificationEmailResult.Accepted; // SMTP acceptance, not inbox/read confirmation.
        }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
        catch(SmtpException e)
        {
            logger.LogWarning("SMTP delivery failed ({FailureType}).",e.GetType().Name);
            return (int)e.StatusCode is >=400 and <500?NotificationEmailResult.TransientFailure:
                (int)e.StatusCode>=500?NotificationEmailResult.PermanentFailure:NotificationEmailResult.Unknown;
        }
        catch(Exception e)
        {
            logger.LogWarning("Email delivery unavailable ({FailureType}).",e.GetType().Name);
            return e is ArgumentException or OptionsValidationException?NotificationEmailResult.PermanentFailure:NotificationEmailResult.Unknown;
        }
    }
}
