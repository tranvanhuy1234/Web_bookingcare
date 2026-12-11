using BookingCare.API.Hubs;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Chat;
using Microsoft.AspNetCore.SignalR;
namespace BookingCare.API.Realtime;
public sealed class SignalRChatSender(IHubContext<ChatHub> hub,IChatPresenceService registry,IChatAuthorizationService auth,IConversationRepository conversations,
    ITokenService tokens,TimeProvider time,ChatOptions options,ILogger<SignalRChatSender> logger):IChatRealtimeSender
{
    private async Task<bool> ValidAsync(ChatConnection c,CancellationToken ct)
    {
        if(c.ExpiresAt>time.GetUtcNow().UtcDateTime&&await tokens.ValidateSessionAsync(c.UserId,c.SessionId,ct) is not null)return true;
        registry.Remove(c.Id,out _,out _);c.Abort();return false;
    }
    public async Task PublishAsync(ChatSignal signal,CancellationToken ct=default)
    {
        if(!options.EnableRealtimeChat)return;
        if(!new[]{"MessageReceived","MessageUpdated","MessageDeleted","MessageRead","ConversationUpdated","UnreadCountChanged","TypingStarted","TypingStopped","UserOnline","UserOffline"}.Contains(signal.Event))
            throw new ArgumentException("Unknown chat event.");
        var id=ChatRules.Parse(signal.ConversationId);var conversation=await conversations.GetForChatAsync(id,ct:ct);
        if(conversation is null)return;
        foreach(var member in conversation.Members)
        {
            try{
                var recipient=await auth.ConversationAsync(id,ct:ct,trustedUserId:member.UserId);
                if(!recipient.User.CanConnect){foreach(var stale in registry.ForUser(member.UserId)){registry.Remove(stale.Id,out _,out _);stale.Abort();}continue;}
            }
            catch(BookingCare.Application.Exceptions.NotFoundException){continue;}
            catch(BookingCare.Application.Exceptions.ForbiddenException){continue;}
            catch(BookingCare.Application.Exceptions.UnauthorizedException){continue;}
            foreach(var c in registry.ForUser(member.UserId))
            {
                if(!await ValidAsync(c,ct))continue;
                if(signal.Event is not ("ConversationUpdated" or "UnreadCountChanged")&&!registry.HasJoined(c.Id,id))continue;
                try{await hub.Clients.Client(c.Id).SendAsync(signal.Event,new {conversationId=signal.ConversationId,messageId=signal.MessageId,
                    userId=signal.UserId,readerUserId=signal.Event=="MessageRead"?signal.UserId:null,lastReadMessageId=signal.LastReadMessageId},ct);}
                catch(Exception e) when(e is not OperationCanceledException||!ct.IsCancellationRequested){logger.LogWarning("Chat delivery unavailable ({FailureType}).",e.GetType().Name);}
            }
        }
    }
    public async Task<IReadOnlyList<PresenceDto>> PresenceAsync(long id,CancellationToken ct=default)
    {
        var state=await auth.ConversationAsync(id,ct:ct);var result=new List<PresenceDto>();
        foreach(var member in state.Conversation.Members)
        {
            var online=false;
            try
            {
                var eligible=await auth.ConversationAsync(id,ct:ct,trustedUserId:member.UserId);
                if(eligible.User.CanConnect)foreach(var c in registry.ForUser(member.UserId))if(await ValidAsync(c,ct))online=true;
            }
            catch(Exception e) when(e is BookingCare.Application.Exceptions.NotFoundException or BookingCare.Application.Exceptions.ForbiddenException or BookingCare.Application.Exceptions.UnauthorizedException)
            {foreach(var c in registry.ForUser(member.UserId)){registry.Remove(c.Id,out _,out _);c.Abort();}}
            result.Add(new(member.UserId,online));
        }
        return result;
    }
}
