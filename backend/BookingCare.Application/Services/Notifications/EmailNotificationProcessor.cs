using System.Net;
using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Options;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Notifications;
public sealed class EmailNotificationProcessor(INotificationRepository notifications,IUnitOfWork work,IEmailSender sender,NotificationEmailPolicy policy,
    NotificationOptions options,ScheduleClock clock,TimeProvider time,NotificationEmailTemplateFactory templates)
{
    public async Task<IReadOnlyList<long>> CandidatesAsync(CancellationToken ct)
    {
        if(!options.EnableEmailNotifications)return [];
        var now=clock.Now;return await notifications.EmailCandidatesAsync(time.GetUtcNow().UtcDateTime,now.Date,now.Time,options.BatchSize,options.MaxEmailRetries,ct);
    }
    public async Task ProcessAsync(long id,CancellationToken ct)
    {
        if(!options.EnableEmailNotifications)return;
        var now=clock.Now;
        var item=await notifications.GetEligibleForProcessingAsync(id,time.GetUtcNow().UtcDateTime,now.Date,now.Time,true,ct);
        if(item is null || item.EmailStatus is EmailDeliveryStatus.NotRequired or EmailDeliveryStatus.Sent ||
            item.EmailStatus==EmailDeliveryStatus.Failed&&item.RetryCount>=options.MaxEmailRetries)return;
        var recipient=await notifications.GetRecipientAsync(item.UserId,ct);
        if(!policy.CanSend(recipient)||!NotificationEmailPolicy.EmailType(item.Type))
        {item.EmailStatus=EmailDeliveryStatus.NotRequired;await work.SaveChangesAsync(ct);return;}
        if(item.EmailStatus==EmailDeliveryStatus.Failed)item.RetryCount++;
        var template=templates.Create();
        // Deliberately no SQL transaction/lock across SMTP. Eligibility was re-read immediately above.
        NotificationEmailResult result;
        try { result=await sender.SendNotificationAsync(recipient!.Email,template.Subject,template.Html,template.PlainText,ct); }
        catch(OperationCanceledException) when(ct.IsCancellationRequested) { throw; }
        catch(Exception) { result=NotificationEmailResult.Unknown; } // Adapter failure: never retry ambiguous delivery automatically.
        if(result==NotificationEmailResult.Accepted)
        {item.EmailStatus=EmailDeliveryStatus.Sent;item.EmailSentAt=time.GetUtcNow().UtcDateTime;}
        else if(result==NotificationEmailResult.TransientFailure)item.EmailStatus=EmailDeliveryStatus.Failed;
        else item.EmailStatus=EmailDeliveryStatus.NotRequired; // Terminal policy: permanent/unknown delivery is never auto-retried.
        await work.SaveChangesAsync(ct);
    }
}
