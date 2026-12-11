using BookingCare.API.Hubs;
using BookingCare.API.Realtime;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Infrastructure.Realtime;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
namespace BookingCare.Tests.UnitTests.Chat;
public sealed class ChatRealtimeTests
{
    sealed class Setup
    {
        public ChatHarness H=new();public InMemoryChatPresenceService Registry=new(new());public List<(string Client,string Event,object Payload)> Sent=[];
        public HashSet<string> Aborted=[];public bool ValidSession=true,Eligible=true;public SignalRChatSender Sender;
        public Setup()
        {
            H.ConversationFake.Calls["GetForChatAsync"]=_=>Task.FromResult<BookingCare.Domain.Entities.Conversation?>(H.Conversation);
            H.AuthFake.Calls["ConversationAsync"]=a=>Task.FromResult(new ChatState(H.Conversation,H.Appointment,new((int?)a[4]??10,true,false,Eligible)));
            var token=InterfaceFake.Create<ITokenService>(out var t);t.Calls["ValidateSessionAsync"]=_=>Task.FromResult<CurrentUserDto?>(ValidSession?new(10,"Synthetic","synthetic@example.test",null,["Patient"]):null);
            var hub=InterfaceFake.Create<IHubContext<ChatHub>>(out var h);var clients=InterfaceFake.Create<IHubClients>(out var cs);h.Calls["get_Clients"]=_=>clients;
            cs.Calls["Client"]=a=>{var id=(string)a[0]!;var proxy=InterfaceFake.Create<ISingleClientProxy>(out var p);p.Calls["SendCoreAsync"]=b=>{Sent.Add((id,(string)b[0]!,((object?[])b[1]!)[0]!));return Task.CompletedTask;};return proxy;};
            Sender=new(hub,Registry,H.Auth,H.Repo,token,H.Time,H.Options,NullLogger<SignalRChatSender>.Instance);
        }
        public void Add(string id,int user=10,bool join=false,bool expired=false)
        {
            Registry.Add(new(id,user,Guid.NewGuid(),H.Time.Value.UtcDateTime.AddMinutes(expired?-1:15),()=>Aborted.Add(id)));if(join)Registry.Join(id,ChatHarness.Id);
        }
    }
    [Fact]public async Task Message_delivery_requires_join_and_revalidated_membership_no_group_broadcast()
    {
        var x=new Setup();x.Add("joined",join:true);x.Add("notJoined");x.Add("otherMember",20,true);x.Add("unrelated",30,true);
        await x.Sender.PublishAsync(new("MessageReceived",ChatRulesId,MessageId:"9007199254740994"));
        Assert.Equal(new[]{"joined","otherMember"},x.Sent.Select(s=>s.Client));
        Assert.All(x.Sent,s=>{Assert.DoesNotContain("content",System.Text.Json.JsonSerializer.Serialize(s.Payload),StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("session",System.Text.Json.JsonSerializer.Serialize(s.Payload),StringComparison.OrdinalIgnoreCase);});
    }
    const string ChatRulesId="9007199254740993";
    [Theory][InlineData("ConversationUpdated")][InlineData("UnreadCountChanged")]
    public async Task List_and_unread_invalidation_reach_all_eligible_member_tabs(string name)
    {
        var x=new Setup();x.Add("a");x.Add("b");x.Add("doctor",20);
        await x.Sender.PublishAsync(new(name,ChatRulesId));Assert.Equal(3,x.Sent.Count);
    }
    [Theory][InlineData(true)][InlineData(false)]
    public async Task Expired_or_revoked_connections_are_aborted_and_receive_nothing(bool expired)
    {
        var x=new Setup();x.Add("a",join:true,expired:expired);if(!expired)x.ValidSession=false;
        await x.Sender.PublishAsync(new("MessageReceived",ChatRulesId));
        Assert.Empty(x.Sent);Assert.Contains("a",x.Aborted);Assert.Empty(x.Registry.ForUser(10));
    }
    [Fact]public async Task Ineligible_profile_is_not_realtime_eligible()
    {
        var x=new Setup{Eligible=false};x.Add("a",join:true);
        await x.Sender.PublishAsync(new("MessageReceived",ChatRulesId));Assert.Empty(x.Sent);Assert.Contains("a",x.Aborted);
    }
    [Fact]public async Task Presence_is_conversation_scoped_and_prunes_revoked_session()
    {
        var x=new Setup();x.Add("a");x.Add("other",20);var p=await x.Sender.PresenceAsync(ChatHarness.Id);Assert.Equal(2,p.Count);Assert.All(p,r=>Assert.True(r.IsOnline));
        x.ValidSession=false;p=await x.Sender.PresenceAsync(ChatHarness.Id);Assert.All(p,r=>Assert.False(r.IsOnline));Assert.Equal(2,x.Aborted.Count);
    }
}
