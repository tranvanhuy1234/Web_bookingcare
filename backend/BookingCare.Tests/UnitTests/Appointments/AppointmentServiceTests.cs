using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Enums;
namespace BookingCare.Tests.UnitTests.Appointments;
public sealed class AppointmentServiceTests
{
    [Fact] public async Task Booking_pending_snapshot_history_one_commit()
    {
        var h=new AppointmentHarness();var a=await h.Service.CreateAsync(h.Request);
        Assert.Equal(AppointmentStatus.Pending,a.Status);Assert.Equal(200000,a.ConsultationFee);Assert.Null(a.Patient);
        Assert.Single(h.Histories);Assert.Null(h.Histories[0].OldStatus);Assert.Equal(10,h.Histories[0].ChangedByUserId);
        Assert.Equal(1,h.Work.Commits);Assert.Equal("Administration",h.Locks[0]);Assert.True(h.Locks.IndexOf("Patient")<h.Locks.IndexOf("Schedule31"));
    }
    [Fact] public async Task Secondary_specialty_and_zero_fee_allowed()
    { var h=new AppointmentHarness();h.Doctor.ConsultationFee=0;var a=await h.Service.CreateAsync(h.Request with{SpecialtyId=2});Assert.Equal(2,a.SpecialtyId);Assert.Equal(0,a.ConsultationFee); }
    [Theory] [InlineData("doctor")] [InlineData("specialty")] [InlineData("link")] [InlineData("blocked")] [InlineData("schedule")] [InlineData("slotdoctor")] [InlineData("expired")] [InlineData("occupied")] [InlineData("overlap")]
    public async Task Booking_invalid_conditions_do_not_save(string condition)
    {
        var h=new AppointmentHarness();
        switch(condition){case"doctor":h.Eligible=false;break;case"specialty":h.SpecialtyActive=false;break;case"link":h.LinkActive=false;break;case"blocked":h.Slots[41].IsBlocked=true;break;case"schedule":h.Slots[41].DoctorSchedule.IsActive=false;break;case"slotdoctor":h.Slots[41].DoctorSchedule.DoctorId=99;break;case"expired":h.Slots[41].DoctorSchedule.WorkDate=new(2026,12,8);break;case"occupied":h.Occupied=true;break;case"overlap":h.Overlap=true;break;}
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateAsync(h.Request));Assert.Empty(h.Added);Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Changed_fee_reports_current_value_without_create()
    {
        var h=new AppointmentHarness();var e=await Assert.ThrowsAsync<AppointmentConflictException>(()=>h.Service.CreateAsync(h.Request with{ExpectedConsultationFee=100}));
        Assert.Equal("CONSULTATION_FEE_CHANGED",e.ErrorCode);Assert.Equal(200000m,e.Extensions["currentConsultationFee"]);Assert.Empty(h.Added);
    }
    [Fact] public async Task History_failure_never_commits()
    { var h=new AppointmentHarness {HistoryError=new InvalidOperationException("synthetic")};await Assert.ThrowsAsync<InvalidOperationException>(()=>h.Service.CreateAsync(h.Request));Assert.Equal(0,h.Work.Commits);Assert.Equal(1,h.Work.Rollbacks); }
    [Fact] public async Task Persistence_unique_code_is_not_misreported_as_slot()
    { var h=new AppointmentHarness();h.Errors.Code="APPOINTMENT_CODE_CONFLICT";h.Work.SaveError=new Exception("synthetic");var e=await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateAsync(h.Request));Assert.Equal("APPOINTMENT_CODE_CONFLICT",e.ErrorCode);Assert.Equal(0,h.Work.Commits); }
    [Fact] public async Task Code_collision_is_bounded_before_add()
    {var h=new AppointmentHarness {CodeCollision=true};await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateAsync(h.Request));Assert.Empty(h.Added); }
    [Fact] public async Task Confirm_excludes_itself_and_preserves_fee()
    {
        var h=new AppointmentHarness();h.Old.Status=AppointmentStatus.Pending;var a=await h.Service.TransitionAsync(AppointmentActor.Doctor,50,"confirm",AppointmentHarness.Token,null);
        Assert.Equal(AppointmentStatus.Confirmed,a.Status);Assert.NotNull(h.Old.ConfirmedAt);Assert.Equal(100000,h.Old.ConsultationFee);
        Assert.Single(h.Histories);Assert.Single(h.OriginalVersions);
    }
    [Fact] public async Task Confirm_expired_denied_but_reject_allowed()
    {
        var h=new AppointmentHarness();h.Old.Status=AppointmentStatus.Pending;h.Time.Value=DateTimeOffset.Parse("2026-12-10T02:00:00Z");
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.TransitionAsync(AppointmentActor.Doctor,50,"confirm",AppointmentHarness.Token,null));
        Assert.Empty(h.Histories);await h.Service.TransitionAsync(AppointmentActor.Doctor,50,"reject",AppointmentHarness.Token,"unavailable");
        Assert.Equal(AppointmentStatus.Rejected,h.Old.Status);Assert.Null(h.Old.CancelledAt);Assert.Null(h.Old.CancellationReason);Assert.Equal("unavailable",h.Histories[0].Note);
    }
    [Theory] [InlineData(120,true)] [InlineData(119,false)]
    public async Task Patient_cancel_boundary(int minutes,bool allowed)
    {
        var h=new AppointmentHarness();h.Time.Value=new DateTimeOffset(h.Clock.ToUtc(new(2026,12,10),new(8,0))).AddMinutes(-minutes);
        if(allowed){await h.Service.TransitionAsync(AppointmentActor.Patient,50,"cancel",AppointmentHarness.Token,"change");Assert.Equal("change",h.Old.CancellationReason);Assert.NotNull(h.Old.CancelledAt);}
        else await Assert.ThrowsAsync<ConflictException>(()=>h.Service.TransitionAsync(AppointmentActor.Patient,50,"cancel",AppointmentHarness.Token,"change"));
    }
    [Fact] public async Task Confirmed_started_cancel_denied_for_admin()
    {var h=new AppointmentHarness();h.Time.Value=DateTimeOffset.Parse("2026-12-10T01:00:00Z");await Assert.ThrowsAsync<ConflictException>(()=>h.Service.TransitionAsync(AppointmentActor.Admin,50,"cancel",AppointmentHarness.Token,"change"));Assert.Empty(h.Histories);}
    [Theory] [InlineData("complete")] [InlineData("no-show")]
    public async Task End_boundary_required(string action)
    {
        var h=new AppointmentHarness();h.Time.Value=DateTimeOffset.Parse("2026-12-10T01:29:59Z");
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.TransitionAsync(AppointmentActor.Doctor,50,action,AppointmentHarness.Token,null));
        h.Time.Value=DateTimeOffset.Parse("2026-12-10T01:30:00Z");
        await h.Service.TransitionAsync(AppointmentActor.Doctor,50,action,AppointmentHarness.Token,null);
        Assert.Equal(action=="complete"?AppointmentStatus.Completed:AppointmentStatus.NoShow,h.Old.Status);
        Assert.Equal(action=="complete",h.Old.CompletedAt.HasValue);
    }
    [Fact] public async Task Reschedule_keeps_old_identifiers_fee_reason_and_creates_two_histories()
    {
        var h=new AppointmentHarness();var r=await h.Service.RescheduleAsync(AppointmentActor.Patient,50,new(41,"move",200000,AppointmentHarness.Token));
        Assert.Equal(AppointmentStatus.Rescheduled,h.Old.Status);Assert.Equal(40,h.Old.TimeSlotId);Assert.Equal(100000,h.Old.ConsultationFee);Assert.Equal("Original reason",h.Old.Reason);
        Assert.Equal(50,r.NewAppointment.RescheduledFromId);Assert.Equal(AppointmentStatus.Pending,r.NewAppointment.Status);Assert.Equal(200000,r.NewAppointment.ConsultationFee);
        Assert.Equal(2,h.Histories.Count);Assert.Equal("move",h.Histories[0].Note);Assert.Null(h.Added[0].ConfirmedAt);Assert.Equal(1,h.Work.Commits);
    }
    [Theory] [InlineData("pending")] [InlineData("occupied")] [InlineData("doctor")] [InlineData("same")] [InlineData("fee")] [InlineData("overlap")]
    public async Task Failed_reschedule_does_not_change_old_before_validation(string reason)
    {
        var h=new AppointmentHarness();var r=new RescheduleAppointmentRequest(41,"move",200000,AppointmentHarness.Token);
        switch(reason){case"pending":h.Old.Status=AppointmentStatus.Pending;break;case"occupied":h.Occupied=true;break;case"doctor":h.Slots[41].DoctorSchedule.DoctorId=99;break;case"same":r=r with{NewTimeSlotId=40};break;case"fee":r=r with{ExpectedConsultationFee=1};break;case"overlap":h.Overlap=true;break;}
        var previous=h.Old.Status;await Assert.ThrowsAnyAsync<Exception>(()=>h.Service.RescheduleAsync(AppointmentActor.Patient,50,r));
        Assert.Equal(previous,h.Old.Status);Assert.Empty(h.Histories);Assert.Empty(h.Added);Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Foreign_patient_and_doctor_resources_hidden()
    {
        var h=new AppointmentHarness();h.Old.PatientId=99;await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.DetailAsync(AppointmentActor.Patient,50));
        h.Old.DoctorId=99;await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.HistoryAsync(AppointmentActor.Doctor,50,new()));
    }
    [Fact] public async Task Endpoint_actor_not_union_of_multi_role_user_permissions()
    {
        var h=new AppointmentHarness();await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.TransitionAsync(AppointmentActor.Patient,50,"confirm",AppointmentHarness.Token,null));
        await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.RescheduleAsync(AppointmentActor.Doctor,50,new(41,"move",200000,AppointmentHarness.Token)));
    }
    [Fact] public async Task Stale_version_rejected_without_history()
    {var h=new AppointmentHarness();await Assert.ThrowsAsync<ConflictException>(()=>h.Service.TransitionAsync(AppointmentActor.Admin,50,"cancel",Convert.ToBase64String(new byte[8]),"change"));Assert.Empty(h.Histories);}
    [Fact] public async Task Admin_role_does_not_grant_patient_booking()
    {
        var h=new AppointmentHarness();h.User.UserRoles=h.User.UserRoles.Where(r=>r.Role.Name=="Admin").ToList();
        await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.CreateAsync(h.Request));Assert.Empty(h.Added);
    }
    [Fact] public async Task Admin_can_resolve_inactive_patient_pending_without_new_booking_validation()
    {
        var h=new AppointmentHarness();h.Old.Status=AppointmentStatus.Pending;h.Patient=h.Patient! with{IsActive=false,UserIsActive=false};
        await h.Service.TransitionAsync(AppointmentActor.Admin,50,"cancel",AppointmentHarness.Token,"cleanup");
        Assert.Equal(AppointmentStatus.Cancelled,h.Old.Status);
    }
    [Fact] public async Task Reschedule_save_failure_never_commits()
    {
        var h=new AppointmentHarness();h.Work.SaveError=new Exception("synthetic");h.Errors.Code="CONCURRENCY_CONFLICT";
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.RescheduleAsync(AppointmentActor.Patient,50,new(41,"move",200000,AppointmentHarness.Token)));
        Assert.Equal(0,h.Work.Commits);Assert.Equal(1,h.Work.Rollbacks);
        // Fake references are not a database: SQL rollback restoration is explicitly not asserted here.
    }
    [Fact] public async Task Patient_query_cannot_override_ownership()
    {
        var h=new AppointmentHarness();await h.Service.ListAsync(AppointmentActor.Patient,new(new()){PatientId=999,DoctorId=999});
        Assert.Equal(11,h.LastQuery!.PatientId);Assert.Null(h.LastQuery.DoctorId);
    }
}
