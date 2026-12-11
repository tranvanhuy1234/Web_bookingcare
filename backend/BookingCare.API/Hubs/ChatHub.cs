using System.Security.Claims;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
namespace BookingCare.API.Hubs;
[Authorize(Roles="Patient,Doctor")]
public sealed class ChatHub(IChatAuthorizationService auth,IChatPresenceService registry,IChatRealtimeSender sender,IConversationRepository conversations,
    ITokenService tokens,TimeProvider time,ChatOptions options):Hub
{
    private async Task<ChatConnection> CheckAsync()
    {
        var c=registry.Find(Context.ConnectionId)??throw new HubException("CHAT_SESSION_INVALID");
        if(c.ExpiresAt<=time.GetUtcNow().UtcDateTime||await tokens.ValidateSessionAsync(c.UserId,c.SessionId,Context.ConnectionAborted) is null)
        {registry.Remove(c.Id,out _,out _);Context.Abort();throw new HubException("CHAT_SESSION_INVALID");}
        var u=await auth.CurrentAsync(Context.ConnectionAborted);if(!u.CanConnect){Context.Abort();throw new HubException("CHAT_ACCESS_DENIED");}
        return c;
    }
    public override async Task OnConnectedAsync()
    {
        var user=await auth.CurrentAsync(Context.ConnectionAborted);
        if(!options.EnableRealtimeChat||!user.CanConnect||!Guid.TryParse(Context.User?.FindFirstValue("sid"),out var sid)||
            !long.TryParse(Context.User?.FindFirstValue("exp"),out var exp)||exp<=0||exp>DateTimeOffset.MaxValue.ToUnixTimeSeconds()){Context.Abort();return;}
        if(DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime<=time.GetUtcNow().UtcDateTime){Context.Abort();return;}
        foreach(var old in registry.ForUser(user.UserId))
            if(old.ExpiresAt<=time.GetUtcNow().UtcDateTime||await tokens.ValidateSessionAsync(old.UserId,old.SessionId,Context.ConnectionAborted) is null)
            {registry.Remove(old.Id,out _,out _);old.Abort();}
        var first=registry.Add(new(Context.ConnectionId,user.UserId,sid,DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime,Context.Abort));
        if(first)foreach(var id in await conversations.RelatedChatIdsAsync(user,100,Context.ConnectionAborted))
            await sender.PublishAsync(new("UserOnline",ChatRules.Id(id),UserId:user.UserId),Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
    public async Task JoinConversation(string conversationId)
    {
        await CheckAsync();var id=ChatRules.Parse(conversationId);conversationId=ChatRules.Id(id);await auth.ConversationAsync(id,ct:Context.ConnectionAborted);
        registry.Join(Context.ConnectionId,id);await Groups.AddToGroupAsync(Context.ConnectionId,"conversation:"+conversationId,Context.ConnectionAborted);
    }
    public async Task LeaveConversation(string conversationId)
    {
        await CheckAsync();var id=ChatRules.Parse(conversationId);conversationId=ChatRules.Id(id);
        var stop=registry.StopTyping(Context.ConnectionId,id,time.GetUtcNow().UtcDateTime);registry.Leave(Context.ConnectionId,id);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId,"conversation:"+conversationId,Context.ConnectionAborted);
        if(stop)await sender.PublishAsync(new("TypingStopped",conversationId,UserId:registry.Find(Context.ConnectionId)?.UserId),Context.ConnectionAborted);
    }
    public async Task StartTyping(string conversationId)
    {
        var id=ChatRules.Parse(conversationId);conversationId=ChatRules.Id(id);
        // Throttle before database work; rejected spam emits nothing and discloses nothing.
        if(!registry.StartTyping(Context.ConnectionId,id,time.GetUtcNow().UtcDateTime))return;
        var c=await CheckAsync();
        try{await auth.ConversationAsync(id,true,ct:Context.ConnectionAborted);}
        catch{registry.StopTyping(Context.ConnectionId,id,time.GetUtcNow().UtcDateTime);throw;}
        await sender.PublishAsync(new("TypingStarted",conversationId,UserId:c.UserId),Context.ConnectionAborted);
    }
    public async Task StopTyping(string conversationId)
    {
        var c=await CheckAsync();var id=ChatRules.Parse(conversationId);conversationId=ChatRules.Id(id);await auth.ConversationAsync(id,true,ct:Context.ConnectionAborted);
        if(registry.StopTyping(c.Id,id,time.GetUtcNow().UtcDateTime))await sender.PublishAsync(new("TypingStopped",conversationId,UserId:c.UserId),Context.ConnectionAborted);
    }
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var offline=registry.Remove(Context.ConnectionId,out var c,out var ids);
        if(c is not null)foreach(var id in ids)
        {
            try{await sender.PublishAsync(new(offline?"UserOffline":"ConversationUpdated",ChatRules.Id(id),UserId:c.UserId),CancellationToken.None);}
            catch{ /* Disconnected/revoked actor cannot disclose another resource. */ }
        }
        await base.OnDisconnectedAsync(exception);
    }
}
