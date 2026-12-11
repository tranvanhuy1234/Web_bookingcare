using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Notifications;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Notifications;
public sealed class NotificationRulesTests
{
    internal static AppointmentNoticeContext Context=>new(51,"BC-UNIT",10,20,new(2026,12,10),new(8,0),AppointmentStatus.Confirmed,50);
    [Theory]
    [InlineData(AppointmentNoticeKind.Created,AppointmentActor.Patient,2)]
    [InlineData(AppointmentNoticeKind.Confirmed,AppointmentActor.Doctor,1)]
    [InlineData(AppointmentNoticeKind.Confirmed,AppointmentActor.Admin,2)]
    [InlineData(AppointmentNoticeKind.Rejected,AppointmentActor.Doctor,1)]
    [InlineData(AppointmentNoticeKind.Rejected,AppointmentActor.Admin,2)]
    [InlineData(AppointmentNoticeKind.Cancelled,AppointmentActor.Patient,2)]
    [InlineData(AppointmentNoticeKind.Cancelled,AppointmentActor.Admin,2)]
    [InlineData(AppointmentNoticeKind.Cancelled,AppointmentActor.Doctor,1)]
    [InlineData(AppointmentNoticeKind.Rescheduled,AppointmentActor.Patient,2)]
    [InlineData(AppointmentNoticeKind.Rescheduled,AppointmentActor.Admin,2)]
    [InlineData(AppointmentNoticeKind.Completed,AppointmentActor.Doctor,1)]
    [InlineData(AppointmentNoticeKind.NoShow,AppointmentActor.Admin,1)]
    public async Task Recipient_matrix_and_stable_event_keys(AppointmentNoticeKind kind,AppointmentActor actor,int count)
    {
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);
        r.Calls["GetAppointmentContextAsync"]=_=>Task.FromResult<AppointmentNoticeContext?>(Context);
        var capture=new CaptureCreator();var options=new NotificationOptions{EnableReminderNotifications=false};
        var handler=new AppointmentNotificationHandler(repo,capture,new(capture,new(new FixedClock(),new()),new FixedClock(),options));
        var e=new AppointmentNoticeEvent(51,kind,actor,30,50);
        await handler.HandleAsync(e);var first=capture.Items.ToArray();capture.Items.Clear();await handler.HandleAsync(e);
        Assert.Equal(count,first.Length);Assert.Contains(first,x=>x.User==10&&!x.Doctor);
        Assert.Equal(first.Select(x=>x.Key),capture.Items.Select(x=>x.Key));
        if(kind==AppointmentNoticeKind.Rescheduled)Assert.All(first,x=>Assert.Contains("50:Rescheduled:51:",x.Key));
    }
    [Fact] public async Task Same_user_in_both_roles_receives_one_patient_reference()
    {
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);
        r.Calls["GetAppointmentContextAsync"]=_=>Task.FromResult<AppointmentNoticeContext?>(Context with{DoctorUserId=10});
        var c=new CaptureCreator();var t=new FixedClock();
        await new AppointmentNotificationHandler(repo,c,new(c,new(t,new()),t,new(){EnableReminderNotifications=false}))
            .HandleAsync(new(51,AppointmentNoticeKind.Created,AppointmentActor.Patient,10));
        Assert.False(Assert.Single(c.Items).Doctor);
    }
    [Theory][InlineData(25,2)][InlineData(24,2)][InlineData(5,1)][InlineData(2,1)][InlineData(1,0)][InlineData(0,0)]
    public async Task Reminder_targets_skip_past_but_include_exact_boundary(int hours,int count)
    {
        var c=new CaptureCreator();var t=new FixedClock();var clock=new ScheduleClock(t,new());
        t.Value=new DateTimeOffset(clock.ToUtc(Context.WorkDate,Context.StartTime)).AddHours(-hours);
        await new ReminderScheduler(c,clock,t,new()).ScheduleAsync(Context);
        Assert.Equal(count,c.Items.Count);Assert.All(c.Items,x=>{Assert.Equal(10,x.User);Assert.True(x.Due>=t.GetUtcNow().UtcDateTime);Assert.Contains("Reminder",x.Key);});
    }
    [Theory][InlineData(AppointmentStatus.Pending)][InlineData(AppointmentStatus.Cancelled)][InlineData(AppointmentStatus.Rescheduled)][InlineData(AppointmentStatus.Completed)][InlineData(AppointmentStatus.NoShow)][InlineData(AppointmentStatus.Rejected)]
    public async Task Only_confirmed_schedules_reminders(AppointmentStatus status)
    {var c=new CaptureCreator();var t=new FixedClock();await new ReminderScheduler(c,new(t,new()),t,new()).ScheduleAsync(Context with{Status=status});Assert.Empty(c.Items);}
    [Theory][InlineData(AppointmentNoticeKind.Created)][InlineData(AppointmentNoticeKind.Confirmed)][InlineData(AppointmentNoticeKind.Rejected)][InlineData(AppointmentNoticeKind.Cancelled)][InlineData(AppointmentNoticeKind.Rescheduled)][InlineData(AppointmentNoticeKind.Completed)][InlineData(AppointmentNoticeKind.NoShow)]
    public void Templates_fit_schema_and_preserve_recipient_reference(AppointmentNoticeKind kind)
    {
        var f=new NotificationTemplateFactory();var p=f.Create(Context,kind,false,false);var d=f.Create(Context,kind,true,false);
        Assert.InRange(p.Title.Length,1,200);Assert.InRange(p.Content.Length,1,1000);
        Assert.EndsWith(".Patient",p.ReferenceType);Assert.EndsWith(".Doctor",d.ReferenceType);Assert.Equal("51",p.ReferenceId);
        if(kind==AppointmentNoticeKind.NoShow){Assert.Equal(NotificationType.System,p.Type);Assert.StartsWith("AppointmentNoShow.",p.ReferenceType);}
        if(kind==AppointmentNoticeKind.Rescheduled)Assert.Contains("10/12/2026",p.Content);
    }
    [Fact] public async Task Creator_requires_transaction_and_deduplicates_staged_keys_without_saving()
    {
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);var w=new FakeWork();var added=new List<Notification>();
        r.Calls["LockDedupAsync"]=_=>Task.CompletedTask;
        r.Calls["GetByDeduplicationKeyAsync"]=_=>Task.FromResult<Notification?>(null);
        r.Calls["GetRecipientAsync"]=_=>Task.FromResult<NotificationRecipient?>(new(10,"allowed@example.test",true,false));
        r.Calls["AddAsync"]=a=>{added.Add((Notification)a[0]!);return Task.CompletedTask;};
        var creator=new NotificationCreator(repo,w,new NotificationTemplateFactory(),new(new()),new FixedClock());
        await Assert.ThrowsAsync<InvalidOperationException>(()=>creator.CreateAsync(Context,AppointmentNoticeKind.Created,10,false,"key",null));
        await w.BeginTransactionAsync();
        await creator.CreateAsync(Context,AppointmentNoticeKind.Created,10,false,"key",null);
        await creator.CreateAsync(Context,AppointmentNoticeKind.Created,10,false,"key",null);
        var item=Assert.Single(added);Assert.Null(item.PublishedAt);Assert.Null(item.ReadAt);Assert.False(item.IsRead);
        Assert.Equal(EmailDeliveryStatus.NotRequired,item.EmailStatus);Assert.Equal(0,w.Saves);Assert.Equal(0,w.Commits);
    }
    [Fact] public async Task Persisted_dedup_key_does_not_add()
    {
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);var w=new FakeWork();await w.BeginTransactionAsync();
        r.Calls["LockDedupAsync"]=_=>Task.CompletedTask;r.Calls["GetByDeduplicationKeyAsync"]=_=>Task.FromResult<Notification?>(new());
        await new NotificationCreator(repo,w,new NotificationTemplateFactory(),new(new()),new FixedClock()).CreateAsync(Context,AppointmentNoticeKind.Created,10,false,"existing",null);
        Assert.Equal(0,w.Saves);
    }
    [Theory][InlineData(false,true,false,"allowed@example.test",false)][InlineData(true,true,false,"ALLOWED@example.test",true)][InlineData(true,false,false,"allowed@example.test",false)][InlineData(true,true,true,"allowed@example.test",false)][InlineData(true,true,false,"other@example.test",false)]
    public void Email_requires_optin_active_recipient_and_explicit_allowlist(bool enabled,bool active,bool deleted,string email,bool expected)
    {Assert.Equal(expected,new NotificationEmailPolicy(new(){EnableEmailNotifications=enabled,AllowedEmailRecipients=["allowed@example.test"]}).CanSend(new(10,email,active,deleted)));}
    [Fact] public void Defaults_are_safe_and_email_cannot_be_enabled_without_allowlist()
    {
        var o=new NotificationOptions();Assert.True(o.IsValid());Assert.False(o.EnableHostedWorkers);Assert.False(o.EnableEmailNotifications);
        o.EnableEmailNotifications=true;Assert.False(o.IsValid());o.AllowedEmailRecipients=["allowed@example.test"];Assert.True(o.IsValid());
        o.ReminderHours=[2,2];Assert.False(o.IsValid());
    }
    [Fact] public void Email_is_generic_and_uses_only_configured_login_url()
    {
        var t=new NotificationEmailTemplateFactory(new(){FrontendBaseUrl="https://booking.example.test"}).Create();
        Assert.Contains("https://booking.example.test/login",t.Html);Assert.Contains("/login",t.PlainText);
        Assert.DoesNotContain("BC-UNIT",t.Html);Assert.DoesNotContain("08:00",t.PlainText);
    }
}
internal sealed class CaptureCreator:INotificationCreator
{
    public Task CreateChatAsync(BookingCare.Application.DTOs.Chat.ChatNotice n,string key,CancellationToken ct=default) { Items.Add((n.RecipientId,false,key,null));return Task.CompletedTask; }
    public Task CreateReviewAsync(BookingCare.Application.DTOs.Reviews.ReviewNoticeEvent e,int user,bool doctor,string key,CancellationToken ct=default)
    {Items.Add((user,doctor,key,null));return Task.CompletedTask;}
    public List<(int User,bool Doctor,string Key,DateTime? Due)> Items=[];
    public Task CreateAsync(AppointmentNoticeContext a,AppointmentNoticeKind kind,int user,bool doctor,string key,DateTime? due,CancellationToken ct=default)
    {Items.Add((user,doctor,key,due));return Task.CompletedTask;}
}
