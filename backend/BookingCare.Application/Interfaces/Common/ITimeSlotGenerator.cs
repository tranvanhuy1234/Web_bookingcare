using BookingCare.Application.DTOs.Schedules;
namespace BookingCare.Application.Interfaces.Common;
public interface ITimeSlotGenerator
{
    IReadOnlyList<TimeRangeRequest> Generate(IReadOnlyList<TimeRangeRequest> ranges);
}
