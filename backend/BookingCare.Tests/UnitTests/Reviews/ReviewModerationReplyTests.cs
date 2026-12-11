using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Services.Reviews;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Reviews;
public sealed class ReviewModerationReplyTests
{
    public static IEnumerable<object[]> Transitions()
    {
        foreach(var status in Enum.GetValues<ReviewModerationStatus>())
        foreach(var action in new[]{"approve","reject","hide","publish"})
            yield return [status,action,(status,action) is (ReviewModerationStatus.Pending,"approve" or "reject") or (ReviewModerationStatus.Published,"hide") or (ReviewModerationStatus.Hidden,"publish")];
    }
    [Theory][MemberData(nameof(Transitions))]
    public void Policy_only_allows_declared_transitions(ReviewModerationStatus current,string action,bool allowed)
    {if(allowed)Assert.NotEqual(current,new ReviewModerationPolicy().Next(current,action));else Assert.Throws<ConflictException>(()=>new ReviewModerationPolicy().Next(current,action));}
    [Theory][InlineData("approve",ReviewModerationStatus.Pending,ReviewModerationStatus.Published,ReviewNoticeKind.Approved)][InlineData("reject",ReviewModerationStatus.Pending,ReviewModerationStatus.Rejected,ReviewNoticeKind.Rejected)][InlineData("hide",ReviewModerationStatus.Published,ReviewModerationStatus.Hidden,ReviewNoticeKind.Hidden)][InlineData("publish",ReviewModerationStatus.Hidden,ReviewModerationStatus.Published,ReviewNoticeKind.Published)]
    public async Task Moderation_updates_decision_and_stages_event_in_same_transaction(string action,ReviewModerationStatus start,ReviewModerationStatus next,ReviewNoticeKind kind)
    {
        var h=new ReviewHarness(){CurrentId=30};h.Item!.ModerationStatus=start;
        var result=await h.Moderation.ModerateAsync(100,action,h.Version,"Privacy policy");
        Assert.Equal(next,result.Review.ModerationStatus);Assert.Equal(4,result.Review.Rating);Assert.Equal("Original review",result.Review.Comment);
        Assert.Equal(30,result.ModeratedByUserId);Assert.Equal(kind,Assert.Single(h.Events).Kind);Assert.Equal(h.Version,h.Events[0].Version);
        Assert.Equal(2,h.Work.Saves);Assert.Equal(1,h.Work.Commits);Assert.Equal(action is "hide" or "reject"?"Privacy policy":null,result.Review.ModerationReason);
    }
    [Theory][InlineData("reject")][InlineData("hide")]
    public async Task Reason_is_required_and_bounded(string action)
    {
        var h=new ReviewHarness(){CurrentId=30};
        await Assert.ThrowsAsync<ValidationException>(()=>h.Moderation.ModerateAsync(100,action,h.Version," "));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Moderation.ModerateAsync(100,action,h.Version,new('x',501)));Assert.Empty(h.Locks);
    }
    [Theory][InlineData(10)][InlineData(20)]
    public async Task Multi_role_admin_cannot_moderate_own_authored_or_received_review(int user)
    {
        var h=new ReviewHarness(){CurrentId=user};
        var e=await Assert.ThrowsAsync<ForbiddenException>(()=>h.Moderation.ModerateAsync(100,"approve",h.Version,null));
        Assert.Equal("MODERATION_CONFLICT_OF_INTEREST",e.ErrorCode);Assert.Equal(0,h.Work.Commits);Assert.Equal(0,h.Work.Saves);
        Assert.False((await h.Moderation.GetReviewByIdAsync(100)).CanModerate);
    }
    [Fact] public async Task Doctor_only_role_cannot_use_admin_service()
    {var h=new ReviewHarness(){CurrentId=20,Roles=["Doctor"]};await Assert.ThrowsAsync<ForbiddenException>(()=>h.Moderation.ModerateAsync(100,"approve",h.Version,null));}
    [Fact] public async Task Deleted_or_stale_review_cannot_be_moderated()
    {
        var h=new ReviewHarness(){CurrentId=30};h.Item!.IsDeleted=true;
        Assert.Equal("REVIEW_DELETED",(await Assert.ThrowsAsync<ConflictException>(()=>h.Moderation.ModerateAsync(100,"approve",h.Version,null))).ErrorCode);
        h.Item.IsDeleted=false;var version=h.Version;h.Item.Comment="New content patient submitted";
        Assert.Equal("CONCURRENCY_CONFLICT",(await Assert.ThrowsAsync<ConflictException>(()=>h.Moderation.ModerateAsync(100,"approve",version,null))).ErrorCode);Assert.Empty(h.Events);
    }
    [Fact] public async Task Distinct_approvals_under_a_frozen_clock_have_distinct_persisted_event_versions()
    {
        var h=new ReviewHarness(){CurrentId=30};
        await h.Moderation.ModerateAsync(100,"approve",h.Version,null);var first=h.Events.Single().Version;
        h.CurrentId=10;h.Work.Saves=0;await h.Service.UpdateReviewAsync(100,new(2,"Changed content",h.Version));
        h.Work.Saves=0;await h.Service.UpdateReviewAsync(100,new(4,"Original review",h.Version));
        h.CurrentId=30;h.Work.Saves=0;await h.Moderation.ModerateAsync(100,"approve",h.Version,null);
        Assert.Equal(2,h.Events.Count);Assert.NotEqual(first,h.Events[1].Version);
    }
    [Fact] public async Task Notification_failure_rolls_back_without_commit()
    {
        var h=new ReviewHarness(){CurrentId=30,NotificationError=new InvalidOperationException("Fake event failure")};
        await Assert.ThrowsAsync<InvalidOperationException>(()=>h.Moderation.ModerateAsync(100,"approve",h.Version,null));
        Assert.Equal(1,h.Work.Rollbacks);Assert.Equal(0,h.Work.Commits);Assert.Equal(1,h.Work.Saves);
    }
    [Fact] public async Task Persistence_failure_never_stages_notification_or_commits()
    {
        var h=new ReviewHarness(){CurrentId=30};h.Work.SaveError=new InvalidOperationException("Fake save failure");
        await Assert.ThrowsAsync<InvalidOperationException>(()=>h.Moderation.ModerateAsync(100,"approve",h.Version,null));Assert.Empty(h.Events);Assert.Equal(0,h.Work.Commits);
    }
    [Theory][InlineData(ReviewModerationStatus.Pending)][InlineData(ReviewModerationStatus.Hidden)][InlineData(ReviewModerationStatus.Rejected)]
    public async Task Doctor_cannot_read_or_reply_unpublished_reviews(ReviewModerationStatus status)
    {
        var h=new ReviewHarness(){CurrentId=20};h.Item!.ModerationStatus=status;
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.GetDoctorReviewByIdAsync(100));
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Replies.CreateReplyAsync(100,new("Reply",h.Version)));Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Foreign_doctor_and_deleted_review_are_hidden()
    {
        var h=new ReviewHarness(){CurrentId=20,DoctorProfileId=99};h.Published();
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Replies.CreateReplyAsync(100,new("Reply",h.Version)));
        h.DoctorProfileId=21;h.Item!.IsDeleted=true;await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.GetDoctorReviewByIdAsync(100));
    }
    [Fact] public async Task Reply_create_update_noop_delete_do_not_change_patient_content_or_moderation()
    {
        var h=new ReviewHarness(){CurrentId=20};h.Published();
        var created=await h.Replies.CreateReplyAsync(100,new("Thank you",h.Version));Assert.Equal("Thank you",created.DoctorReply);Assert.NotNull(created.RepliedAt);
        Assert.Equal(ReviewNoticeKind.ReplyCreated,Assert.Single(h.Events).Kind);
        Assert.Equal("REPLY_ALREADY_EXISTS",(await Assert.ThrowsAsync<ConflictException>(()=>h.Replies.CreateReplyAsync(100,new("Overwrite",h.Version)))).ErrorCode);
        h.Events.Clear();var version=h.Version;var saves=h.Work.Saves;
        await h.Replies.UpdateReplyAsync(100,new("Thank you",version));Assert.Equal(version,h.Version);Assert.Equal(saves,h.Work.Saves);
        await h.Replies.UpdateReplyAsync(100,new("Updated reply",h.Version));Assert.Empty(h.Events);
        await h.Replies.DeleteReplyAsync(100,h.Version);Assert.Null(h.Item!.DoctorReply);Assert.Null(h.Item.RepliedAt);
        Assert.Equal(4,h.Item.Rating);Assert.Equal("Original review",h.Item.Comment);Assert.Equal(ReviewModerationStatus.Published,h.Item.ModerationStatus);
    }
    [Theory][InlineData("")][InlineData("   ")]
    public async Task Empty_reply_is_rejected(string reply)
    {var h=new ReviewHarness(){CurrentId=20};h.Published();await Assert.ThrowsAsync<ValidationException>(()=>h.Replies.CreateReplyAsync(100,new(reply,h.Version)));}
    [Fact] public async Task Overlong_reply_and_missing_existing_reply_are_rejected()
    {
        var h=new ReviewHarness(){CurrentId=20};h.Published();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Replies.CreateReplyAsync(100,new(new('x',2001),h.Version)));
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Replies.UpdateReplyAsync(100,new("No previous",h.Version)));
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Replies.DeleteReplyAsync(100,h.Version));
    }
}
