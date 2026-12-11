using BookingCare.Application.Exceptions;
using BookingCare.Application.DTOs.Schedules;
namespace BookingCare.Tests.UnitTests.Schedules;
public sealed class TimeSlotServiceTests
{
    [Fact] public async Task Add_updates_parent_version_contract()
    {
        var h=new ScheduleHarness(); await h.SlotService.AddAsync(false,30,new(ScheduleHarness.Ranges(),ScheduleHarness.Token));
        Assert.Equal(3,h.Schedule.TimeSlots.Count); Assert.Single(h.OriginalVersions); Assert.Equal(1,h.Work.Commits);
    }
    [Fact] public async Task Duplicate_add_rejected()
    { var h=new ScheduleHarness(); await Assert.ThrowsAsync<ConflictException>(()=>h.SlotService.AddAsync(false,30,new(ScheduleHarness.Ranges(8,9),ScheduleHarness.Token))); Assert.Single(h.Schedule.TimeSlots); Assert.Equal(0,h.Work.Saves); }
    [Fact] public async Task Delete_unused_and_preserve_parent()
    { var h=new ScheduleHarness(); await h.SlotService.DeleteAsync(false,30,40,ScheduleHarness.Token); Assert.Contains(40,h.Deleted); Assert.Equal(30,h.Schedule.Id); }
    [Fact] public async Task History_prevents_delete()
    { var h=new ScheduleHarness {HasHistory=true}; await Assert.ThrowsAsync<ConflictException>(()=>h.SlotService.DeleteAsync(false,30,40,ScheduleHarness.Token)); Assert.Empty(h.Deleted); }
    [Theory] [InlineData(true)] [InlineData(false)]
    public async Task Expired_prevents_delete_and_block(bool delete)
    {
        var h=new ScheduleHarness(); h.Schedule.WorkDate=new(2026,12,8);
        if(delete) await Assert.ThrowsAsync<ConflictException>(()=>h.SlotService.DeleteAsync(false,30,40,ScheduleHarness.Token));
        else await Assert.ThrowsAsync<ConflictException>(()=>h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token)],true,"closed"));
        Assert.Equal(0,h.Work.Commits);
    }
    [Fact] public async Task Block_then_unblock_reason_cleared()
    {
        var h=new ScheduleHarness(); await h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token)],true," reason ");
        Assert.Equal("reason",h.Schedule.TimeSlots.First().BlockReason);
        await h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token)],false,null);
        Assert.Null(h.Schedule.TimeSlots.First().BlockReason);
    }
    [Theory] [InlineData("")] [InlineData(" ")]
    public async Task Empty_reason_rejected(string reason)
    { var h=new ScheduleHarness(); await Assert.ThrowsAsync<ValidationException>(()=>h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token)],true,reason)); Assert.Equal(0,h.Work.Commits); }
    [Fact] public async Task Long_reason_rejected()
    { var h=new ScheduleHarness(); await Assert.ThrowsAsync<ValidationException>(()=>h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token)],true,new string('x',256))); }
    [Fact] public async Task Occupied_prevents_block()
    { var h=new ScheduleHarness(); h.Occupied.Add(40); await Assert.ThrowsAsync<ConflictException>(()=>h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token)],true,"closed")); }
    [Fact] public async Task Batch_invalid_member_no_partial_mutation()
    {
        var h=new ScheduleHarness(); await Assert.ThrowsAsync<NotFoundException>(()=>h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token),new(999,ScheduleHarness.Token)],true,"closed"));
        Assert.False(h.Schedule.TimeSlots.First().IsBlocked); Assert.Equal(0,h.Work.Saves);
    }
    [Fact] public async Task Batch_duplicate_ids_rejected()
    { var h=new ScheduleHarness(); await Assert.ThrowsAsync<ValidationException>(()=>h.SlotService.BlockAsync(false,30,[new(40,ScheduleHarness.Token),new(40,ScheduleHarness.Token)],true,"closed")); }
    [Fact] public async Task Batch_block_unblock_single_commit_each()
    {
        var h=new ScheduleHarness(); h.Schedule.TimeSlots.Add(new(){Id=41,DoctorScheduleId=30,StartTime=new(9,0),EndTime=new(9,30),RowVersion=ScheduleHarness.Version});
        SlotVersionRequest[] selected=[new(40,ScheduleHarness.Token),new(41,ScheduleHarness.Token)];
        await h.SlotService.BlockAsync(false,30,selected,true,"closed"); Assert.All(h.Schedule.TimeSlots,t=>Assert.True(t.IsBlocked));
        Assert.Equal(1,h.Work.Commits);
        await h.SlotService.BlockAsync(false,30,selected,false,null); Assert.All(h.Schedule.TimeSlots,t=>Assert.False(t.IsBlocked)); Assert.Equal(2,h.Work.Commits);
    }
    [Fact] public async Task Inactive_schedule_prevents_add()
    { var h=new ScheduleHarness(); h.Schedule.IsActive=false; await Assert.ThrowsAsync<ConflictException>(()=>h.SlotService.AddAsync(false,30,new(ScheduleHarness.Ranges(),ScheduleHarness.Token))); }
}
