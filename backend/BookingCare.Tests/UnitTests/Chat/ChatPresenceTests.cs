using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Options;
using BookingCare.Infrastructure.Realtime;
namespace BookingCare.Tests.UnitTests.Chat;
public sealed class ChatPresenceTests
{
    static ChatConnection C(string id,int user=10)=>new(id,user,Guid.NewGuid(),DateTime.UtcNow.AddMinutes(15),()=>{});
    [Fact]public void Two_tabs_remain_online_until_last_disconnect()
    {
        var r=new InMemoryChatPresenceService(new());Assert.True(r.Add(C("a")));Assert.False(r.Add(C("b")));r.Join("a",1);
        Assert.False(r.Remove("a",out var removed,out var joined));Assert.Equal("a",removed!.Id);Assert.Equal(new long[]{1},joined);Assert.Single(r.ForUser(10));
        Assert.True(r.Remove("b",out _,out _));Assert.Empty(r.ForUser(10));Assert.False(r.Remove("unknown",out _,out _));
    }
    [Fact]public void Subscription_limit_is_bounded_and_join_is_idempotent()
    {
        var r=new InMemoryChatPresenceService(new(){MaxJoinedConversations=1});r.Add(C("a"));r.Join("a",1);r.Join("a",1);
        Assert.Throws<InvalidOperationException>(()=>r.Join("a",2));r.Leave("a",1);Assert.False(r.HasJoined("a",1));r.Join("a",2);Assert.True(r.HasJoined("a",2));
    }
    [Fact]public void Typing_requires_join_and_is_throttled_and_multi_tab_aware()
    {
        var r=new InMemoryChatPresenceService(new());r.Add(C("a"));r.Add(C("b"));var now=DateTime.UtcNow;
        Assert.False(r.StartTyping("a",1,now));r.Join("a",1);r.Join("b",1);
        Assert.True(r.StartTyping("a",1,now));Assert.False(r.StartTyping("a",1,now.AddMilliseconds(999)));Assert.True(r.StartTyping("a",1,now.AddSeconds(1)));
        Assert.True(r.StartTyping("b",1,now));Assert.False(r.StopTyping("a",1,now));Assert.True(r.StopTyping("b",1,now));Assert.False(r.StopTyping("b",1,now));
    }
    [Fact]public void Expired_other_tab_typing_does_not_block_stop()
    {
        var r=new InMemoryChatPresenceService(new());r.Add(C("a"));r.Add(C("b"));r.Join("a",1);r.Join("b",1);var now=DateTime.UtcNow;
        r.StartTyping("a",1,now);r.StartTyping("b",1,now);Assert.True(r.StopTyping("a",1,now.AddSeconds(6)));
    }
    [Fact]public void Global_and_per_user_connection_limits_are_enforced()
    {
        var r=new InMemoryChatPresenceService(new(){MaxConnections=2,MaxConnectionsPerUser=1});r.Add(C("a"));
        Assert.Throws<InvalidOperationException>(()=>r.Add(C("b")));r.Add(C("c",20));Assert.Throws<InvalidOperationException>(()=>r.Add(C("d",30)));
    }
}
