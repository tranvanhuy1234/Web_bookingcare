using System.Security.Claims;
using BookingCare.API.Hubs;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Options;
using Microsoft.AspNetCore.SignalR;
namespace BookingCare.API.Realtime;
public sealed class NotificationUserIdProvider:IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)=>int.TryParse(connection.User?.FindFirstValue("sub"),out var id)&&id>0?id.ToString(System.Globalization.CultureInfo.InvariantCulture):null;
}
public sealed class SignalRNotificationSender(IHubContext<NotificationHub> hub,NotificationConnectionRegistry registry,
    ITokenService tokens,TimeProvider time,NotificationOptions options):INotificationRealtimeSender
{
    public async Task SendAsync(int userId,string eventName,string? notificationId,CancellationToken ct=default)
    {
        if(!options.EnableRealtimeNotifications)return;
        if(eventName is not ("NotificationReceived" or "NotificationRead" or "AllNotificationsRead" or "UnreadCountChanged"))
            throw new ArgumentException("Unknown notification event.");
        foreach(var connection in registry.ForUser(userId))
        {
            if(connection.ExpiresUtc<=time.GetUtcNow().UtcDateTime||await tokens.ValidateSessionAsync(userId,connection.SessionId,ct) is null)
            {connection.Abort();registry.Remove(connection.ConnectionId);continue;}
            await hub.Clients.Client(connection.ConnectionId).SendAsync(eventName,new {notificationId},ct);
        }
    }
}
