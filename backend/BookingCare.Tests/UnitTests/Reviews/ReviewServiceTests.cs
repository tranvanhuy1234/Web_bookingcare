using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Services.Reviews;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Reviews;
public sealed class ReviewServiceTests
{
    [Theory][InlineData(AppointmentStatus.Pending)][InlineData(AppointmentStatus.Confirmed)][InlineData(AppointmentStatus.Cancelled)][InlineData(AppointmentStatus.Rejected)][InlineData(AppointmentStatus.NoShow)][InlineData(AppointmentStatus.Rescheduled)]
    public async Task Non_completed_never_creates_or_claims_eligibility(AppointmentStatus status)
    {
        var h=new ReviewHarness(false){Status=status};Assert.False((await h.Service.GetReviewEligibilityAsync(50)).CanReview);
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateReviewAsync(new(50,5,null)));Assert.Equal(0,h.Adds);Assert.Equal(0,h.Work.Commits);
    }
    [Theory][InlineData(1)][InlineData(2)][InlineData(3)][InlineData(4)][InlineData(5)]
    public async Task Create_completed_pending_rating_without_comment_or_notification(int rating)
    {
        var h=new ReviewHarness(false);Assert.True((await h.Service.GetReviewEligibilityAsync(50)).CanReview);
        var result=await h.Service.CreateReviewAsync(new(50,rating,"  "));
        Assert.False(result.Restored);Assert.Equal(ReviewModerationStatus.Pending,result.Review.ModerationStatus);Assert.Null(result.Review.Comment);
        Assert.Null(result.Review.DoctorReply);Assert.Equal(1,h.Adds);Assert.Empty(h.Events);Assert.Equal(1,h.Work.Commits);
        Assert.Equal(new[]{"Administration","Appointment:50","User:10","User:20"},h.Locks);
    }
    [Theory][InlineData(0)][InlineData(6)][InlineData(-1)]
    public async Task Invalid_rating_is_validation_error_before_write(int rating)
    {var h=new ReviewHarness(false);await Assert.ThrowsAsync<ValidationException>(()=>h.Service.CreateReviewAsync(new(50,rating,null)));Assert.Empty(h.Locks);}
    [Fact] public async Task Overlong_comment_and_duplicate_review_are_rejected()
    {
        var h=new ReviewHarness();await Assert.ThrowsAsync<ValidationException>(()=>h.Service.CreateReviewAsync(new(50,5,new('x',2001))));
        var e=await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateReviewAsync(new(50,5,null)));Assert.Equal("REVIEW_ALREADY_EXISTS",e.ErrorCode);Assert.Equal(0,h.Adds);
    }
    [Fact] public async Task Foreign_appointment_does_not_expose_existing_review_id()
    {
        var h=new ReviewHarness(){PatientProfileId=99};
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.GetReviewEligibilityAsync(50));
        await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.CreateReviewAsync(new(50,5,null)));Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Historical_doctor_not_public_does_not_block_patient_review()
    {var h=new ReviewHarness(false){PublicEligible=false,DoctorActive=false};Assert.True((await h.Service.GetReviewEligibilityAsync(50)).CanReview);await h.Service.CreateReviewAsync(new(50,4,null));Assert.Equal(1,h.Adds);}
    [Fact] public async Task Inactive_patient_or_wrong_role_cannot_write()
    {
        var h=new ReviewHarness(false){PatientActive=false};Assert.False((await h.Service.GetReviewEligibilityAsync(50)).CanReview);
        await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.CreateReviewAsync(new(50,4,null)));h.PatientActive=true;h.Roles=["Admin"];
        await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.CreateReviewAsync(new(50,4,null)));
    }
    [Theory][InlineData(ReviewModerationStatus.Pending)][InlineData(ReviewModerationStatus.Published)][InlineData(ReviewModerationStatus.Rejected)]
    public async Task Changed_content_resets_moderation_and_reply(ReviewModerationStatus status)
    {
        var h=new ReviewHarness();h.Item!.ModerationStatus=status;h.Item.DoctorReply="Old reply";h.Item.RepliedAt=h.Time.Value.UtcDateTime;
        h.Item.ModeratedByUserId=30;h.Item.ModeratedAt=h.Time.Value.UtcDateTime;h.Item.ModerationReason="Old moderation";
        var r=await h.Service.UpdateReviewAsync(100,new(2,"New content",h.Version));
        Assert.Equal(ReviewModerationStatus.Pending,r.ModerationStatus);Assert.Null(r.DoctorReply);Assert.Null(h.Item.ModeratedAt);Assert.Null(h.Item.ModeratedByUserId);Assert.Null(h.Item.ModerationReason);Assert.Empty(h.Events);
    }
    [Theory][InlineData(ReviewModerationStatus.Pending)][InlineData(ReviewModerationStatus.Published)][InlineData(ReviewModerationStatus.Rejected)]
    public async Task Noop_preserves_version_moderation_reply_and_timestamps(ReviewModerationStatus status)
    {
        var h=new ReviewHarness();h.Item!.ModerationStatus=status;h.Item.DoctorReply="Keep";var before=h.Version;
        var r=await h.Service.UpdateReviewAsync(100,new(h.Item.Rating,h.Item.Comment,before));
        Assert.Equal(before,r.ExpectedVersion);Assert.Equal(status,r.ModerationStatus);Assert.Equal("Keep",r.DoctorReply);Assert.Null(r.UpdatedAt);Assert.Equal(0,h.Work.Saves);Assert.Empty(h.Events);
    }
    [Fact] public async Task Hidden_edit_is_forbidden_and_stale_version_never_overwrites()
    {
        var h=new ReviewHarness();h.Item!.ModerationStatus=ReviewModerationStatus.Hidden;
        Assert.Equal("REVIEW_HIDDEN",(await Assert.ThrowsAsync<ConflictException>(()=>h.Service.UpdateReviewAsync(100,new(3,"changed",h.Version)))).ErrorCode);
        h.Item.ModerationStatus=ReviewModerationStatus.Pending;var old=h.Version;h.Item.Comment="Changed by another request";
        Assert.Equal("CONCURRENCY_CONFLICT",(await Assert.ThrowsAsync<ConflictException>(()=>h.Service.UpdateReviewAsync(100,new(5,"overwrite",old)))).ErrorCode);
        Assert.Equal(0,h.Work.Commits);Assert.Equal(2,h.Work.Rollbacks);
    }
    [Fact] public async Task Delete_is_soft_and_restore_reuses_id_createdat()
    {
        var h=new ReviewHarness();var created=h.Item!.CreatedAt;
        await h.Service.DeleteReviewAsync(100,h.Version);Assert.True(h.Item.IsDeleted);Assert.NotNull(h.Item.DeletedAt);Assert.Equal(0,h.Adds);
        Assert.True((await h.Service.GetReviewEligibilityAsync(50)).CanRestore);
        // Fresh service scope in production. This fake UoW permits sequential transactions to inspect business state.
        var restored=await h.Service.CreateReviewAsync(new(50,5,"Again"));Assert.True(restored.Restored);
        Assert.Equal(100,restored.Review.Id);Assert.Equal(created,restored.Review.CreatedAt);Assert.False(restored.Review.IsDeleted);Assert.Null(restored.Review.DeletedAt);Assert.Equal(0,h.Adds);
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateReviewAsync(new(50,4,null)));
    }
    [Fact] public async Task Hidden_restore_keeps_hidden_decision_and_resets_reply()
    {
        var h=new ReviewHarness();h.Item!.ModerationStatus=ReviewModerationStatus.Hidden;h.Item.IsDeleted=true;h.Item.ModeratedByUserId=30;
        h.Item.ModeratedAt=h.Time.Value.UtcDateTime;h.Item.ModerationReason="Privacy";h.Item.DoctorReply="Old";
        var r=(await h.Service.CreateReviewAsync(new(50,3,"New current text"))).Review;
        Assert.Equal(ReviewModerationStatus.Hidden,r.ModerationStatus);Assert.Equal("Privacy",r.ModerationReason);Assert.Equal(30,h.Item.ModeratedByUserId);Assert.Null(r.DoctorReply);Assert.False(r.CanEdit);
    }
    [Fact] public void Requests_do_not_expose_mass_assignment_fields()
    {
        Assert.Equal(new[]{"AppointmentId","Rating","Comment"},typeof(CreateReviewRequest).GetProperties().Select(p=>p.Name));
        Assert.Equal(new[]{"Rating","Comment","ExpectedVersion"},typeof(UpdateReviewRequest).GetProperties().Select(p=>p.Name));
    }
    [Theory][InlineData(ReviewModerationStatus.Pending)][InlineData(ReviewModerationStatus.Published)][InlineData(ReviewModerationStatus.Rejected)]
    public async Task Restoring_non_hidden_resets_decision_but_retains_identity(ReviewModerationStatus previous)
    {
        var h=new ReviewHarness();h.Item!.IsDeleted=true;h.Item.ModerationStatus=previous;h.Item.ModeratedByUserId=30;h.Item.ModerationReason="Old";h.Item.DoctorReply="Old";
        var created=h.Item.CreatedAt;var r=(await h.Service.CreateReviewAsync(new(50,2,null))).Review;
        Assert.Equal(100,r.Id);Assert.Equal(50,r.AppointmentId);Assert.Equal(created,r.CreatedAt);Assert.Equal(ReviewModerationStatus.Pending,r.ModerationStatus);
        Assert.Null(r.ModerationReason);Assert.Null(h.Item.ModeratedByUserId);Assert.Null(r.DoctorReply);Assert.Equal(0,h.Adds);
    }
    [Fact] public async Task Inactive_doctor_can_read_history_but_cannot_reply()
    {
        var h=new ReviewHarness(){CurrentId=20,DoctorActive=false};h.Published();var r=await h.Service.GetDoctorReviewByIdAsync(100);
        Assert.False(r.CanReply);await Assert.ThrowsAsync<ForbiddenException>(()=>h.Replies.CreateReplyAsync(100,new("Reply",h.Version)));
    }
    [Theory][InlineData(0)][InlineData(-1)]
    public async Task Invalid_appointment_id_rejected_without_transaction(int id)
    {var h=new ReviewHarness(false);await Assert.ThrowsAsync<ValidationException>(()=>h.Service.CreateReviewAsync(new(id,5,null)));Assert.Empty(h.Locks);}
    [Fact] public async Task Invalid_review_filters_are_rejected_before_query()
    {
        var h=new ReviewHarness();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.GetMyReviewsAsync(new(new()){Rating=6}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.GetMyReviewsAsync(new(new()){FromDate=DateOnly.MinValue}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.GetMyReviewsAsync(new(new()){ToDate=DateOnly.MaxValue}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.GetMyReviewsAsync(new(new()){SortBy="DROP TABLE"}));
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.GetMyReviewsAsync(new(new()){DoctorId=21}));
        Assert.Null(h.LastQuery);
    }
    [Fact] public async Task Patient_and_doctor_queries_use_current_profile_scope()
    {
        var h=new ReviewHarness();await h.Service.GetMyReviewsAsync(new(new()));Assert.Equal(11,h.LastScope!.ProfileId);
        h.CurrentId=20;await h.Service.GetDoctorReviewsAsync(new(new()){ModerationStatus=ReviewModerationStatus.Pending});Assert.Equal(21,h.LastScope!.ProfileId);Assert.Equal(ReviewAudience.Doctor,h.LastScope.Audience);
    }
}
