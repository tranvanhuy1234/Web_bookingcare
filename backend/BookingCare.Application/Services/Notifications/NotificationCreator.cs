using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Notifications;
public sealed class NotificationCreator(INotificationRepository notifications,IUnitOfWork work,INotificationTemplateFactory templates,
    NotificationEmailPolicy email,TimeProvider time):INotificationCreator
{
    private readonly HashSet<string> staged=new(StringComparer.Ordinal);
    public async Task CreateChatAsync(BookingCare.Application.DTOs.Chat.ChatNotice n,string key,CancellationToken ct=default)
    {
        if(!work.HasActiveTransaction)throw new InvalidOperationException("Chat notification requires transaction.");
        if(n.ConversationId<=0||n.MessageId<=0||n.RecipientId<=0||key.Length>200)throw new InvalidOperationException("Invalid chat event.");
        if(staged.Contains(key))return;
        await notifications.LockDedupAsync(key,ct);
        if(await notifications.GetByDeduplicationKeyAsync(key,cancellationToken:ct) is not null)return;
        var template=templates.CreateChat(n.ConversationId);
        await notifications.AddAsync(new(){UserId=n.RecipientId,AppointmentId=n.AppointmentId,Type=template.Type,
            Title=template.Title,Content=template.Content,
            ReferenceType=template.ReferenceType,ReferenceId=template.ReferenceId,CreatedAt=time.GetUtcNow().UtcDateTime,
            DeduplicationKey=key,EmailStatus=EmailDeliveryStatus.NotRequired},ct);
        staged.Add(key);
    }
    public async Task CreateReviewAsync(BookingCare.Application.DTOs.Reviews.ReviewNoticeEvent notice,int userId,bool doctor,string key,CancellationToken ct=default)
    {
        if(!work.HasActiveTransaction)throw new InvalidOperationException("Review notification requires an active transaction.");
        if(notice.ReviewId<=0||notice.AppointmentId<=0||userId<=0||key.Length>200)throw new InvalidOperationException("Invalid review notification.");
        if(staged.Contains(key))return;
        await notifications.LockDedupAsync(key,ct);
        if(await notifications.GetByDeduplicationKeyAsync(key,cancellationToken:ct) is not null)return;
        var template=templates.CreateReview(notice,doctor);
        await notifications.AddAsync(new(){UserId=userId,AppointmentId=notice.AppointmentId,Type=template.Type,Title=template.Title,Content=template.Content,
            ReferenceType=template.ReferenceType,ReferenceId=template.ReferenceId,CreatedAt=time.GetUtcNow().UtcDateTime,DeduplicationKey=key,EmailStatus=EmailDeliveryStatus.NotRequired},ct);
        staged.Add(key);
    }
    public async Task CreateAsync(AppointmentNoticeContext a,AppointmentNoticeKind kind,int userId,bool doctor,string key,DateTime? scheduledAt,CancellationToken ct=default)
    {
        if(!work.HasActiveTransaction)throw new InvalidOperationException("Notification creation requires the appointment transaction.");
        if(a.Id<=0||userId<=0||key.Length>200)throw new InvalidOperationException("Invalid notification event.");
        if(staged.Contains(key))return;
        await notifications.LockDedupAsync(key,ct);
        if(await notifications.GetByDeduplicationKeyAsync(key,cancellationToken:ct) is not null)return;
        var template=templates.Create(a,kind,doctor,scheduledAt.HasValue);
        if(template.Title.Length>200||template.Content.Length>1000)throw new InvalidOperationException("Notification template exceeds schema limits.");
        var recipient=await notifications.GetRecipientAsync(userId,ct);
        await notifications.AddAsync(new(){UserId=userId,AppointmentId=a.Id,Type=template.Type,Title=template.Title,Content=template.Content,
            ReferenceType=template.ReferenceType,ReferenceId=template.ReferenceId,CreatedAt=time.GetUtcNow().UtcDateTime,ScheduledAt=scheduledAt,
            DeduplicationKey=key,EmailStatus=NotificationEmailPolicy.EmailType(template.Type)&&email.CanSend(recipient)?EmailDeliveryStatus.Pending:EmailDeliveryStatus.NotRequired},ct);
        staged.Add(key);
    }
}
