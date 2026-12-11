using BookingCare.API.Hubs;
using BookingCare.API.Realtime;
using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
namespace BookingCare.Tests.UnitTests.Notifications;
public sealed class NotificationRealtimeTests
{
    [Theory][InlineData(true,false)][InlineData(false,false)][InlineData(true,true)]
    public async Task Sender_checks_session_expiry_and_only_targets_recipient_connections(bool valid,bool expired)
    {
        var t=new FixedClock();var registry=new NotificationConnectionRegistry();var family=Guid.NewGuid();var aborted=0;var sent=0;var validated=0;
        registry.Add(new("own",10,family,t.Value.UtcDateTime.AddMinutes(expired?-1:10),()=>aborted++));
        registry.Add(new("foreign",20,Guid.NewGuid(),t.Value.UtcDateTime.AddMinutes(10),()=>throw new Exception("Foreign session touched")));
        var tokens=InterfaceFake.Create<ITokenService>(out var tok);
        tok.Calls["ValidateSessionAsync"]=a=>{Assert.Equal(10,a[0]);Assert.Equal(family,a[1]);validated++;return Task.FromResult<CurrentUserDto?>(valid?new(10,"Unit","unit@example.test",null,["Patient"]):null);};
        var clients=InterfaceFake.Create<IHubClients>(out var c);var proxy=InterfaceFake.Create<ISingleClientProxy>(out var p);
        c.Calls["Client"]=a=>{Assert.Equal("own",a[0]);return proxy;};
        p.Calls["SendCoreAsync"]=a=>{sent++;Assert.Equal("NotificationReceived",a[0]);var payload=Assert.Single((object?[])a[1]!);var props=payload!.GetType().GetProperties();Assert.Equal("notificationId",Assert.Single(props).Name);Assert.Equal(long.MaxValue.ToString(),props[0].GetValue(payload));return Task.CompletedTask;};
        var hub=InterfaceFake.Create<IHubContext<NotificationHub>>(out var h);h.Calls["get_Clients"]=_=>clients;
        await new SignalRNotificationSender(hub,registry,tokens,t,new()).SendAsync(10,"NotificationReceived",long.MaxValue.ToString());
        Assert.Equal(valid&&!expired?1:0,sent);Assert.Equal(expired?0:1,validated);Assert.Equal(valid&&!expired?0:1,aborted);
        Assert.Single(registry.ForUser(20));
    }
    [Theory][InlineData("/hubs/notifications",true)][InlineData("/hubs/notifications/negotiate",true)][InlineData("/api/notifications",false)][InlineData("/hubs/notifications/evil",false)]
    public async Task Query_tokens_are_scoped_and_redacted_only_at_exact_hub_routes(string path,bool hub)
    {
        var context=new DefaultHttpContext();context.Request.Path=path;context.Request.QueryString=new("?access_token=fake-token&id=abc");
        var called=false;var middleware=new NotificationHubSecurityMiddleware(_=>{called=true;return Task.CompletedTask;},new ConfigurationBuilder().Build());
        await middleware.InvokeAsync(context);Assert.True(called);
        Assert.Equal(hub,context.Items.ContainsKey(NotificationHubSecurityMiddleware.TokenItem));
        Assert.Equal(!hub,context.Request.Query.ContainsKey("access_token"));Assert.True(context.Request.Query.ContainsKey("id"));
    }
    [Fact] public async Task Browser_origin_must_match_configured_origin_before_negotiate()
    {
        var context=new DefaultHttpContext();context.Request.Path="/hubs/notifications/negotiate";context.Request.Headers.Origin="https://evil.example";
        context.Response.Body=new MemoryStream();var called=false;
        await new NotificationHubSecurityMiddleware(_=>{called=true;return Task.CompletedTask;},new ConfigurationBuilder().Build()).InvokeAsync(context);
        Assert.False(called);Assert.Equal(403,context.Response.StatusCode);
    }
}
