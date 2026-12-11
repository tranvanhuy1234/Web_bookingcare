using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Options;
namespace BookingCare.Application.Common;

public sealed class TimeSlotGenerator(ScheduleOptions options) : ITimeSlotGenerator
{
    public IReadOnlyList<TimeRangeRequest> Generate(IReadOnlyList<TimeRangeRequest> ranges)
    {
        if (ranges is null || ranges.Count is < 1 or > 32 || ranges.Any(r => r is null))
            throw new ValidationException("Cần 1–32 khoảng giờ hợp lệ.", "INVALID_TIME_RANGE");
        var sorted = ranges.OrderBy(r => r.StartTime).ToArray();
        foreach (var r in sorted)
            if (r.StartTime >= r.EndTime || r.StartTime < options.EarliestWorkingTime || r.EndTime > options.LatestWorkingTime ||
                r.StartTime.Ticks % TimeSpan.TicksPerMinute != 0 || r.EndTime.Ticks % TimeSpan.TicksPerMinute != 0 ||
                r.StartTime.Minute % 30 != 0 || r.EndTime.Minute % 30 != 0)
                throw new ValidationException("Giờ trong giới hạn phòng khám, đúng mốc 00/30, không qua đêm.", "INVALID_TIME_RANGE");
        for (var i = 1; i < sorted.Length; i++)
            if (sorted[i].StartTime < sorted[i - 1].EndTime)
                throw new ValidationException("Các khoảng giờ bị giao nhau.", "TIME_RANGE_OVERLAP");
        var slots = new List<TimeRangeRequest>();
        foreach (var r in sorted)
            for (var start = r.StartTime; start < r.EndTime; start = start.AddMinutes(30))
                slots.Add(new(start, start.AddMinutes(30)));
        return slots;
    }
}
