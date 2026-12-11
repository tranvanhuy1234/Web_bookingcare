namespace BookingCare.Application.DTOs.Schedules;

public sealed record TimeRangeRequest(TimeOnly StartTime, TimeOnly EndTime);
public sealed record CreateScheduleRequest(DateOnly WorkDate, TimeRangeRequest[] TimeRanges, string? Note);
public sealed record AdminCreateScheduleRequest(int DoctorId, DateOnly WorkDate, TimeRangeRequest[] TimeRanges, string? Note);
public sealed record CreateBatchSchedulesRequest(DateOnly FromDate, DateOnly ToDate, DayOfWeek[] DaysOfWeek, TimeRangeRequest[] TimeRanges, string? Note);
public sealed record AdminCreateBatchSchedulesRequest(int DoctorId, DateOnly FromDate, DateOnly ToDate, DayOfWeek[] DaysOfWeek, TimeRangeRequest[] TimeRanges, string? Note);
public sealed record UpdateScheduleRequest(string? Note, string RowVersion);
public sealed record UpdateScheduleStatusRequest(bool IsActive, string RowVersion);
public sealed record AddTimeSlotsRequest(TimeRangeRequest[] TimeRanges, string ScheduleRowVersion);
public sealed record BlockTimeSlotRequest(string? BlockReason, string RowVersion);
public sealed record UnblockTimeSlotRequest(string RowVersion);
public sealed record SlotVersionRequest(int SlotId, string RowVersion);
public sealed record BatchBlockTimeSlotsRequest(SlotVersionRequest[] Slots, string? BlockReason);
public sealed record BatchUnblockTimeSlotsRequest(SlotVersionRequest[] Slots);
public sealed record AvailableDateDto(DateOnly WorkDate, int AvailableSlotCount);
public sealed record AvailableTimeSlotDto(int TimeSlotId, TimeOnly StartTime, TimeOnly EndTime);
public sealed record BatchScheduleResultDto(int CreatedScheduleCount, int CreatedTimeSlotCount, IReadOnlyList<DateOnly> Dates);
public sealed record TimeSlotDto(int Id, int DoctorScheduleId, TimeOnly StartTime, TimeOnly EndTime,
    bool IsBlocked, string? BlockReason, bool IsBooked, bool IsExpired, string Status, string RowVersion);
public record ScheduleDto(int Id, int DoctorId, string DoctorName, DateOnly WorkDate, bool IsActive,
    int TotalSlots, int AvailableSlots, int BookedSlots, int BlockedSlots, int ExpiredSlots, string RowVersion);
public sealed record ScheduleDetailDto(ScheduleDto Summary, string? Note, DateTime CreatedAt, DateTime? UpdatedAt, IReadOnlyList<TimeSlotDto> TimeSlots);
