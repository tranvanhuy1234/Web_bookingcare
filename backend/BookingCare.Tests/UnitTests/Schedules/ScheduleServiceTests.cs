using BookingCare.Application.Exceptions;
using BookingCare.Application.DTOs.Schedules;
namespace BookingCare.Tests.UnitTests.Schedules;
public sealed class ScheduleServiceTests
{
    [Fact] public async Task Create_atomic_and_generated()
    {
        var h = new ScheduleHarness();
        await h.Service.CreateAsync(false,null,new(new(2026,12,10),ScheduleHarness.Ranges(),"note"));
        Assert.Single(h.Added); Assert.Equal(2,h.Added[0].TimeSlots.Count); Assert.Equal(1,h.Work.Commits);
    }
    [Theory] [InlineData(2026,12,8)] [InlineData(2027,3,10)]
    public async Task Invalid_day_does_not_save(int y,int m,int d)
    {
        var h=new ScheduleHarness();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.CreateAsync(false,null,new(new(y,m,d),ScheduleHarness.Ranges(),null)));
        Assert.Equal(0,h.Work.Saves);
    }
    [Fact] public async Task Today_started_slot_rejected()
    {
        var h=new ScheduleHarness();
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.CreateAsync(false,null,new(new(2026,12,9),ScheduleHarness.Ranges(6,8),null)));
        Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Ineligible_doctor_rejected()
    {
        var h=new ScheduleHarness { Eligible=false };
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateAsync(false,null,new(new(2026,12,10),ScheduleHarness.Ranges(),null)));
        Assert.Empty(h.Added); Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Duplicate_rejected_without_save()
    {
        var h=new ScheduleHarness { Exists=true };
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.CreateAsync(false,null,new(new(2026,12,10),ScheduleHarness.Ranges(),null)));
        Assert.Empty(h.Added); Assert.Equal(0,h.Work.Saves);
    }
    private static CreateBatchSchedulesRequest Batch() => new(new(2026,12,14),new(2026,12,20),[DayOfWeek.Monday,DayOfWeek.Wednesday,DayOfWeek.Friday],ScheduleHarness.Ranges(),null);
    [Fact] public async Task Batch_one_commit() { var h=new ScheduleHarness(); var r=await h.Service.BatchAsync(false,null,Batch()); Assert.Equal(3,r.CreatedScheduleCount); Assert.Equal(6,r.CreatedTimeSlotCount); Assert.Equal(1,h.Work.Saves); }
    [Fact] public async Task Batch_duplicate_no_partial_add()
    {
        var h=new ScheduleHarness(); h.ExistingDates.Add(new(2026,12,16));
        await Assert.ThrowsAsync<ConflictException>(()=>h.Service.BatchAsync(false,null,Batch()));
        Assert.Empty(h.Added); Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Batch_invalid_range_weekday_and_empty_selection()
    {
        var h=new ScheduleHarness();
        foreach(var r in new[]{Batch() with {ToDate=new(2027,1,15)},Batch() with{DaysOfWeek=[]},Batch() with{DaysOfWeek=[DayOfWeek.Monday,DayOfWeek.Monday]},Batch() with{FromDate=new(2026,12,15),ToDate=new(2026,12,15),DaysOfWeek=[DayOfWeek.Monday]}})
            await Assert.ThrowsAsync<ValidationException>(()=>h.Service.BatchAsync(false,null,r));
        Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Note_only_and_original_version()
    {
        var h=new ScheduleHarness(); await h.Service.UpdateAsync(false,30,new("changed",ScheduleHarness.Token));
        Assert.Equal("changed",h.Schedule.Note); Assert.Equal(new DateOnly(2026,12,10),h.Schedule.WorkDate); Assert.Single(h.OriginalVersions);
    }
    [Fact] public async Task Foreign_schedule_hidden()
    { var h=new ScheduleHarness(); h.Schedule.DoctorId=999; await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.DetailAsync(false,30)); }
    [Fact] public async Task Stale_version_rejected()
    { var h=new ScheduleHarness(); await Assert.ThrowsAsync<ConflictException>(()=>h.Service.UpdateAsync(false,30,new("x",Convert.ToBase64String(new byte[8])))); Assert.Equal(0,h.Work.Commits); }
    [Fact] public async Task Pending_blocks_deactivate()
    { var h=new ScheduleHarness {Pending=true}; await Assert.ThrowsAsync<ConflictException>(()=>h.Service.StatusAsync(false,30,new(false,ScheduleHarness.Token))); Assert.True(h.Schedule.IsActive); }
    [Fact] public async Task Activate_requires_future_slots()
    { var h=new ScheduleHarness(); h.Schedule.TimeSlots.Clear(); await Assert.ThrowsAsync<ConflictException>(()=>h.Service.StatusAsync(false,30,new(true,ScheduleHarness.Token))); }
    [Fact] public async Task Deactivate_preserves_slot_block()
    { var h=new ScheduleHarness(); h.Schedule.TimeSlots.First().IsBlocked=true; await h.Service.StatusAsync(false,30,new(false,ScheduleHarness.Token)); Assert.False(h.Schedule.IsActive); Assert.True(h.Schedule.TimeSlots.First().IsBlocked); }
    [Fact] public async Task Save_failure_never_commits_and_maps_conflict()
    {
        var h=new ScheduleHarness(); var error=new Exception("synthetic"); h.Errors.Concurrency=error; h.Work.SaveError=error;
        var e=await Assert.ThrowsAsync<ConflictException>(()=>h.Service.UpdateAsync(false,30,new("new",ScheduleHarness.Token)));
        Assert.Equal("CONCURRENCY_CONFLICT",e.ErrorCode); Assert.Equal(0,h.Work.Commits); Assert.Equal(1,h.Work.Rollbacks);
    }
    [Fact] public async Task Public_defaults_fit_configured_horizon_and_do_not_use_batch_limit()
    {
        var h=new ScheduleHarness(); h.Options.MaxScheduleDaysAhead=1; h.Options.MaxBatchDays=1;
        Assert.Empty(await h.Service.AvailableDatesAsync(20,null,null));
        h.Options.MaxScheduleDaysAhead=90;
        Assert.Empty(await h.Service.AvailableDatesAsync(20,new(2026,12,10),new(2026,12,16)));
    }
    [Fact] public async Task Public_ineligible_is_404()
    { var h=new ScheduleHarness {Eligible=false}; await Assert.ThrowsAsync<NotFoundException>(()=>h.Service.AvailableDatesAsync(20,new(2026,12,10),new(2026,12,16))); }
}
