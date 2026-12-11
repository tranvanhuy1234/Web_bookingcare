using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Email;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Notifications;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.Extensions.Logging.Abstractions;
namespace BookingCare.Tests.UnitTests.Notifications;
public sealed class NotificationProcessingTests
{
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Dispatch_commits_before_signals_even_when_signal_fails(bool failure)
    {
        var w=new FakeWork();var time=new FixedClock();var n=new Notification{Id=long.MaxValue,UserId=10};
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);r.Calls["GetEligibleForProcessingAsync"]=_=>Task.FromResult<Notification?>(n);
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["LockAdministrationAsync"]=_=>Task.CompletedTask;
        var signal=InterfaceFake.Create<INotificationRealtimeSender>(out var s);var ids=new List<string?>();
        s.Calls["SendAsync"]=a=>{Assert.Equal(1,w.Commits);Assert.False(w.HasActiveTransaction);Assert.NotNull(n.PublishedAt);Assert.Equal(10,a[0]);ids.Add((string?)a[2]);if(failure)throw new InvalidOperationException("fake");return Task.CompletedTask;};
        await new NotificationDispatcher(repo,users,w,new(time,new()),time,new(),signal,NullLogger<NotificationDispatcher>.Instance).PublishAsync(n.Id,default);
        Assert.Equal(time.Value.UtcDateTime,n.PublishedAt);Assert.Equal(long.MaxValue.ToString(),ids[0]);Assert.Equal(0,w.Rollbacks);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Ineligible_or_failed_save_never_signals(bool failSave)
    {
        var w=new FakeWork();if(failSave)w.SaveError=new InvalidOperationException("fake");
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);
        r.Calls["GetEligibleForProcessingAsync"]=_=>Task.FromResult<Notification?>(failSave?new(){UserId=10}:null);
        var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["LockAdministrationAsync"]=_=>Task.CompletedTask;
        var signal=InterfaceFake.Create<INotificationRealtimeSender>(out _);var time=new FixedClock();
        var d=new NotificationDispatcher(repo,users,w,new(time,new()),time,new(),signal,NullLogger<NotificationDispatcher>.Instance);
        if(failSave){await Assert.ThrowsAsync<InvalidOperationException>(()=>d.PublishAsync(1,default));Assert.Equal(1,w.Rollbacks);Assert.Equal(0,w.Commits);}
        else{await d.PublishAsync(1,default);Assert.Equal(0,w.Saves);}
    }
    [Theory][InlineData(NotificationEmailResult.Accepted,EmailDeliveryStatus.Sent)][InlineData(NotificationEmailResult.TransientFailure,EmailDeliveryStatus.Failed)][InlineData(NotificationEmailResult.PermanentFailure,EmailDeliveryStatus.NotRequired)][InlineData(NotificationEmailResult.Unknown,EmailDeliveryStatus.NotRequired)]
    public async Task Email_result_policy_has_no_transaction_during_network(NotificationEmailResult result,EmailDeliveryStatus expected)
    {
        var h=new EmailHarness();h.Result=result;await h.Service.ProcessAsync(1,default);
        Assert.Equal(expected,h.Item!.EmailStatus);Assert.Equal(0,h.Item.RetryCount);Assert.Equal(1,h.Sends);Assert.Equal(1,h.Work.Saves);
        Assert.Equal(result==NotificationEmailResult.Accepted,h.Item.EmailSentAt.HasValue);
    }
    [Fact] public async Task Initial_attempt_plus_three_retries_are_bounded()
    {
        var h=new EmailHarness();
        for(var attempt=0;attempt<6;attempt++)await h.Service.ProcessAsync(1,default);
        Assert.Equal(4,h.Sends);Assert.Equal(3,h.Item!.RetryCount);Assert.Equal(EmailDeliveryStatus.Failed,h.Item.EmailStatus);
    }
    [Theory][InlineData(EmailDeliveryStatus.NotRequired)][InlineData(EmailDeliveryStatus.Sent)]
    public async Task Terminal_email_is_never_sent(EmailDeliveryStatus status)
    {var h=new EmailHarness();h.Item!.EmailStatus=status;await h.Service.ProcessAsync(1,default);Assert.Equal(0,h.Sends);Assert.Equal(0,h.Work.Saves);}
    [Fact] public async Task No_retry_option_still_allows_initial_attempt()
    {var h=new EmailHarness();h.Options.MaxEmailRetries=0;await h.Service.ProcessAsync(1,default);await h.Service.ProcessAsync(1,default);Assert.Equal(1,h.Sends);Assert.Equal(0,h.Item!.RetryCount);}
    [Fact] public async Task Disabled_email_does_not_touch_repository()
    {
        var h=new EmailHarness();h.Options.EnableEmailNotifications=false;h.Repository.Calls.Clear();
        Assert.Empty(await h.Service.CandidatesAsync(default));await h.Service.ProcessAsync(1,default);Assert.Equal(0,h.Sends);
    }
    [Fact] public async Task Ineligible_notification_does_not_send_or_save()
    {var h=new EmailHarness();h.Item=null;await h.Service.ProcessAsync(1,default);Assert.Equal(0,h.Sends);Assert.Equal(0,h.Work.Saves);}
    [Fact] public async Task Recipient_allowlist_is_rechecked_before_send()
    {var h=new EmailHarness();h.Options.AllowedEmailRecipients=[];await h.Service.ProcessAsync(1,default);Assert.Equal(0,h.Sends);Assert.Equal(EmailDeliveryStatus.NotRequired,h.Item!.EmailStatus);}
    [Fact] public async Task Inapp_only_type_cannot_send_email()
    {var h=new EmailHarness();h.Item!.Type=NotificationType.AppointmentCompleted;await h.Service.ProcessAsync(1,default);Assert.Equal(0,h.Sends);}
    [Fact] public async Task Unexpected_adapter_failure_is_terminal_and_not_automatically_retried()
    {var h=new EmailHarness();h.Throw=true;await h.Service.ProcessAsync(1,default);await h.Service.ProcessAsync(1,default);Assert.Equal(1,h.Sends);Assert.Equal(EmailDeliveryStatus.NotRequired,h.Item!.EmailStatus);}
    private sealed class EmailHarness
    {
        public NotificationOptions Options=new(){EnableEmailNotifications=true,AllowedEmailRecipients=["allowed@example.test"]};
        public FakeWork Work=new();public int Sends;public bool Throw;public NotificationEmailResult Result=NotificationEmailResult.TransientFailure;
        public Notification? Item=new(){Id=1,UserId=10,PublishedAt=DateTime.UtcNow,Type=NotificationType.AppointmentCreated,EmailStatus=EmailDeliveryStatus.Pending};
        public InterfaceFake Repository;public EmailNotificationProcessor Service;
        public EmailHarness()
        {
            var repo=InterfaceFake.Create<INotificationRepository>(out Repository);
            Repository.Calls["GetEligibleForProcessingAsync"]=_=>Task.FromResult(Item);
            Repository.Calls["GetRecipientAsync"]=_=>Task.FromResult<NotificationRecipient?>(new(10,"allowed@example.test",true,false));
            var sender=InterfaceFake.Create<IEmailSender>(out var s);
            s.Calls["SendNotificationAsync"]=_=>{Assert.False(Work.HasActiveTransaction);Sends++;if(Throw)throw new IOException("fake ambiguous send");return Task.FromResult(Result);};
            var t=new FixedClock();Service=new(repo,Work,sender,new(Options),Options,new(t,new()),t,new(new()));
        }
    }
}
