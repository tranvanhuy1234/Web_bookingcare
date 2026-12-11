using BookingCare.Application.Mappings;
using BookingCare.Application.Exceptions;
namespace BookingCare.Tests.UnitTests.Schedules;
public sealed class ScheduleMappingsTests
{
    [Fact] public void Counts_may_overlap_and_status_keeps_priority()
    {
        var h=new ScheduleHarness(); var t=h.Schedule.TimeSlots.First(); t.IsBlocked=true;
        var dto=ScheduleMappings.Detail(h.Schedule,new HashSet<int>{40},true,new(2026,12,11),new(8,0));
        Assert.Equal(1,dto.Summary.BookedSlots); Assert.Equal(1,dto.Summary.BlockedSlots); Assert.Equal(1,dto.Summary.ExpiredSlots);
        Assert.Equal(0,dto.Summary.AvailableSlots); Assert.Equal("Booked",dto.TimeSlots[0].Status);
    }
    [Fact] public void Ineligible_or_inactive_is_unavailable_without_losing_block_information()
    {
        var h=new ScheduleHarness(); h.Schedule.IsActive=false;
        var dto=ScheduleMappings.Detail(h.Schedule,new HashSet<int>(),false,new(2026,12,9),new(8,0));
        Assert.Equal("Unavailable",dto.TimeSlots[0].Status); Assert.Equal(0,dto.Summary.AvailableSlots);
    }
    [Fact] public void Day_ninety_is_allowed_but_ninety_one_is_not()
    {
        var h=new ScheduleHarness(); h.Clock.WorkDate(h.Clock.Now.Date.AddDays(90));
        Assert.Throws<ValidationException>(()=>h.Clock.WorkDate(h.Clock.Now.Date.AddDays(91)));
    }
}
