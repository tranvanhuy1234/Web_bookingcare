using System.Reflection;
using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Services.Notifications;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
using BookingCare.Infrastructure.BackgroundServices;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories;
using BookingCare.Tests.UnitTests.Appointments;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
namespace BookingCare.Tests.UnitTests.Notifications;
public sealed class NotificationAccessTests
{
    [Fact] public async Task Read_is_conditional_scoped_and_committed_before_invalidation()
    {
        var h=new AccessHarness();await h.Service.ReadAsync(long.MaxValue);
        Assert.Equal(1,h.Work.Commits);Assert.Equal(0,h.Work.Saves);Assert.Equal(2,h.Signals);
    }
    [Fact] public async Task Already_read_preserves_first_read_time_and_does_not_write()
    {var h=new AccessHarness();h.Item=h.Item! with{IsRead=true,ReadAt=h.Time.Value.UtcDateTime.AddHours(-1)};var read=h.Item.ReadAt;await h.Service.ReadAsync(1);Assert.Equal(read,h.Item.ReadAt);Assert.Equal(0,h.Work.Commits);Assert.Equal(0,h.Signals);}
    [Fact] public async Task Foreign_missing_or_unpublished_detail_is_hidden()
    {var h=new AccessHarness();h.Item=null;await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.DetailAsync(2));await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.ReadAsync(2));Assert.Equal(0,h.Work.Commits);}
    [Theory][InlineData(0)][InlineData(3)]
    public async Task Mark_all_signals_only_when_conditional_update_changes_rows(int changed)
    {var h=new AccessHarness();h.Changed=changed;await h.Service.ReadAsync(null);Assert.Null(h.LastId);Assert.Equal(changed==0?0:2,h.Signals);Assert.Equal(0,h.Work.Saves);}
    [Fact] public async Task Count_is_server_authoritative_for_current_user()
    {var h=new AccessHarness();Assert.Equal(125,(await h.Service.CountAsync()).UnreadCount);}
    [Fact] public async Task Signal_failure_does_not_undo_mark_read()
    {var h=new AccessHarness();h.SignalError=true;await h.Service.ReadAsync(1);Assert.Equal(1,h.Work.Commits);Assert.Equal(0,h.Work.Rollbacks);}
    [Fact] public async Task Unknown_type_and_overflow_dates_are_validation_errors()
    {
        var h=new AccessHarness();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.ListAsync(new(new()){Type=(BookingCare.Domain.Enums.NotificationType)99}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.ListAsync(new(new()){ToDate=DateOnly.MaxValue}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.ListAsync(new(new()){FromDate=DateOnly.MinValue}));
    }
    [Fact] public void Sql_translation_has_catchup_antijoin_including_published_siblings_without_connecting()
    {
        using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=localhost;Database=MetadataOnly;Integrated Security=True;TrustServerCertificate=True;").Options);
        var repo=new NotificationRepository(db);
        var method=typeof(NotificationRepository).GetMethod("Eligible",BindingFlags.Instance|BindingFlags.NonPublic)!;
        var q=(IQueryable<Notification>)method.Invoke(repo,[DateTime.UtcNow,new DateOnly(2026,12,10),new TimeOnly(7,0)])!;
        var sql=q.ToQueryString();Assert.Contains("NOT EXISTS",sql);Assert.Contains("[ScheduledAt]",sql);Assert.Contains("[Status]",sql);
        // No PublishedAt condition inside anti-join: an already published newer reminder suppresses the old one.
        Assert.DoesNotContain("PublishedAt",sql[(sql.IndexOf("NOT EXISTS",StringComparison.Ordinal))..]);
        Assert.Equal(System.Data.ConnectionState.Closed,db.Database.GetDbConnection().State);
    }
    [Fact] public async Task Disabled_workers_never_create_a_scope()
    {
        var scopes=InterfaceFake.Create<IServiceScopeFactory>(out _);var t=new FixedClock();
        using var dispatch=new NotificationDispatchWorker(scopes,new(),t,NullLogger<NotificationDispatchWorker>.Instance);
        using var email=new EmailNotificationWorker(scopes,new(){EnableHostedWorkers=true},t,NullLogger<EmailNotificationWorker>.Instance);
        await dispatch.StartAsync(default);await email.StartAsync(default);
        await dispatch.StopAsync(default);await email.StopAsync(default);
    }
    [Fact] public async Task Notification_failure_rolls_back_appointment_transaction()
    {
        var h=new AppointmentHarness();h.Notices.Error=new InvalidOperationException("fake notification failure");
        await Assert.ThrowsAsync<InvalidOperationException>(()=>h.Service.CreateAsync(h.Request));
        Assert.Equal(1,h.Work.Saves);Assert.Equal(0,h.Work.Commits);Assert.Equal(1,h.Work.Rollbacks);
    }
    [Fact] public async Task Reschedule_emits_only_new_appointment_event_with_old_and_new_ids()
    {
        var h=new AppointmentHarness();await h.Service.RescheduleAsync(BookingCare.Application.DTOs.Appointments.AppointmentActor.Patient,50,new(41,"move",200000,AppointmentHarness.Token));
        var e=Assert.Single(h.Notices.Events);Assert.Equal(AppointmentNoticeKind.Rescheduled,e.Kind);
        Assert.Equal(50,e.OldAppointmentId);Assert.Equal(h.Added.Single().Id,e.AppointmentId);
        Assert.Equal(2,h.Work.Saves);Assert.Equal(1,h.Work.Commits);
    }
    private sealed class AccessHarness
    {
        public FakeWork Work=new();public FixedClock Time=new();public int Changed=1,Signals;public bool SignalError;public long? LastId;
        public NotificationDto? Item=new("9223372036854775807",0,"title","content",false,null,51,"Appointment.Patient","51",DateTime.UtcNow,DateTime.UtcNow);
        public NotificationService Service;
        public AccessHarness()
        {
            var repo=InterfaceFake.Create<INotificationRepository>(out var r);
            r.Calls["GetVisibleAsync"]=a=>{Assert.Equal(10,a[0]);return Task.FromResult(Item);};
            r.Calls["MarkReadAsync"]=a=>{Assert.Equal(10,a[0]);Assert.True(Work.HasActiveTransaction);LastId=(long?)a[1];return Task.FromResult(Changed);};
            r.Calls["CountUnreadAsync"]=a=>{Assert.Equal(10,a[0]);return Task.FromResult(125);};
            var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetWithRolesAsync"]=a=>{Assert.Equal(10,a[0]);return Task.FromResult<User?>(new(){Id=10,IsActive=true});};
            var sec=InterfaceFake.Create<IAuthSecurityStore>(out _);var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)10;
            var signal=InterfaceFake.Create<INotificationRealtimeSender>(out var s);s.Calls["SendAsync"]=_=>{Assert.Equal(1,Work.Commits);Assert.False(Work.HasActiveTransaction);Signals++;if(SignalError)throw new InvalidOperationException("fake");return Task.CompletedTask;};
            Service=new(repo,Work,new(users,sec,current),new(Time,new()),Time,signal,NullLogger<NotificationService>.Instance);
        }
    }
}
