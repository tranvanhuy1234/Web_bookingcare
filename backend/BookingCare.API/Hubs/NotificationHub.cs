using System.Security.Claims;
using BookingCare.API.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
namespace BookingCare.API.Hubs;
[Authorize]
public sealed class NotificationHub(NotificationConnectionRegistry registry,TimeProvider time):Hub
{
    public override Task OnConnectedAsync()
    {
        if(!int.TryParse(Context.User?.FindFirstValue("sub"),out var user)||user<=0||
            !Guid.TryParse(Context.User?.FindFirstValue("sid"),out var session)||
            !long.TryParse(Context.User?.FindFirstValue("exp"),out var seconds)||seconds<=0||seconds>253402300799L)
        {Context.Abort();return Task.CompletedTask;}
        var expiry=DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
        if(expiry<=time.GetUtcNow().UtcDateTime){Context.Abort();return Task.CompletedTask;}
        registry.Add(new(Context.ConnectionId,user,session,expiry,Context.Abort));
        return base.OnConnectedAsync();
    }
    public override Task OnDisconnectedAsync(Exception? exception)
    {registry.Remove(Context.ConnectionId);return base.OnDisconnectedAsync(exception);}
    // No client-invokable methods, groups or broadcasts.
}
