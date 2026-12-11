using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Services.Notifications;
using BookingCare.Application.Services.Reviews;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Persistence;
using BookingCare.Tests.UnitTests.Schedules;
using Microsoft.EntityFrameworkCore;
namespace BookingCare.Tests.UnitTests.Reviews;
public sealed class ReviewNotificationTests
{
    [Theory][InlineData(ReviewNoticeKind.Approved,2)][InlineData(ReviewNoticeKind.Rejected,1)][InlineData(ReviewNoticeKind.Hidden,1)][InlineData(ReviewNoticeKind.Published,1)][InlineData(ReviewNoticeKind.ReplyCreated,1)]
    public async Task Review_event_recipient_matrix_is_stable_and_not_sensitive(ReviewNoticeKind kind,int count)
    {
        var c=InterfaceFake.Create<INotificationCreator>(out var fake);var rows=new List<(int User,bool Doctor,string Key)>();
        fake.Calls["CreateReviewAsync"]=a=>{rows.Add(((int)a[1]!, (bool)a[2]!, (string)a[3]!));return Task.CompletedTask;};
        var h=new ReviewNotificationHandler(c);var e=new ReviewNoticeEvent(100,50,10,20,kind,new('A',64));
        await h.HandleAsync(e);var first=rows.ToArray();rows.Clear();await h.HandleAsync(e);
        Assert.Equal(count,rows.Count);Assert.Equal(first,rows);Assert.Contains(rows,x=>x.User==10&&!x.Doctor);
        Assert.All(rows,x=>{Assert.InRange(x.Key.Length,1,200);Assert.DoesNotContain("comment",x.Key,StringComparison.OrdinalIgnoreCase);});
    }
    [Fact] public async Task Reapproval_has_distinct_patient_event_and_only_one_doctor_first_publication_marker()
    {
        var repo=InterfaceFake.Create<INotificationRepository>(out var r);var work=new FakeWork();await work.BeginTransactionAsync();var stored=new Dictionary<string,Notification>();
        r.Calls["LockDedupAsync"]=_=>{Assert.True(work.HasActiveTransaction);return Task.CompletedTask;};
        r.Calls["GetByDeduplicationKeyAsync"]=a=>Task.FromResult(stored.GetValueOrDefault((string)a[0]!));
        r.Calls["AddAsync"]=a=>{var n=(Notification)a[0]!;stored.Add(n.DeduplicationKey!,n);return Task.CompletedTask;};
        var creator=new NotificationCreator(repo,work,new NotificationTemplateFactory(),new(new(){EnableEmailNotifications=true,AllowedEmailRecipients=["allowed@example.test"]}),new FixedClock());
        var handler=new ReviewNotificationHandler(creator);var e=new ReviewNoticeEvent(100,50,10,20,ReviewNoticeKind.Approved,new('A',64));
        await handler.HandleAsync(e);await handler.HandleAsync(e);
        await handler.HandleAsync(e with{Version=new('B',64)});
        Assert.Equal(3,stored.Count);Assert.Single(stored.Values,n=>n.UserId==20);Assert.Equal(2,stored.Values.Count(n=>n.UserId==10));
        Assert.All(stored.Values,n=>{Assert.Equal(EmailDeliveryStatus.NotRequired,n.EmailStatus);Assert.Null(n.PublishedAt);Assert.Null(n.ScheduledAt);Assert.Equal("100",n.ReferenceId);});
        Assert.Equal(NotificationType.NewReview,stored.Values.Single(n=>n.UserId==20).Type);Assert.Equal(0,work.Saves);Assert.Equal(0,work.Commits);
    }
    [Fact] public async Task Multi_role_same_user_has_only_one_notification()
    {
        var creator=InterfaceFake.Create<INotificationCreator>(out var c);var calls=0;
        c.Calls["CreateReviewAsync"]=_=>{calls++;return Task.CompletedTask;};
        await new ReviewNotificationHandler(creator).HandleAsync(new(100,50,10,10,ReviewNoticeKind.Approved,new('A',64)));Assert.Equal(1,calls);
    }
    [Theory][InlineData(ReviewNoticeKind.Approved)][InlineData(ReviewNoticeKind.Rejected)][InlineData(ReviewNoticeKind.Hidden)][InlineData(ReviewNoticeKind.Published)][InlineData(ReviewNoticeKind.ReplyCreated)]
    public void Templates_use_review_reference_and_generic_content(ReviewNoticeKind kind)
    {
        var f=new NotificationTemplateFactory();var e=new ReviewNoticeEvent(100,50,10,20,kind,new('A',64));
        var patient=f.CreateReview(e,false);var doctor=f.CreateReview(e,true);
        Assert.Equal("Review.Patient",patient.ReferenceType);Assert.Equal("Review.Doctor",doctor.ReferenceType);Assert.Equal("100",patient.ReferenceId);
        Assert.Equal(NotificationType.System,patient.Type);Assert.InRange(patient.Content.Length,1,1000);Assert.InRange(doctor.Title.Length,1,200);
    }
    [Fact] public void Only_specific_persistence_conflicts_are_mapped()
    {
        var e=new ReviewPersistenceErrors();Assert.Null(e.ConflictCode(new DbUpdateException("unrelated")));
        Assert.Equal("CONCURRENCY_CONFLICT",e.ConflictCode(new DbUpdateConcurrencyException()));
    }
}
