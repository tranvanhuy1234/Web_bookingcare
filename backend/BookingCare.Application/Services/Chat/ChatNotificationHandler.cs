using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Notifications;
namespace BookingCare.Application.Services.Chat;
public sealed class ChatNotificationHandler(INotificationCreator creator):IChatNotificationHandler
{
    public Task HandleAsync(ChatNotice n,CancellationToken ct=default)=>creator.CreateChatAsync(n,$"Message:{n.MessageId}:Received:{n.RecipientId}",ct);
}
