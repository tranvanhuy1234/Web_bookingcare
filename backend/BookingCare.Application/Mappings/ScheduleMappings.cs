using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Mappings;

public static class ScheduleMappings
{
    public static ScheduleDetailDto Detail(DoctorSchedule schedule, IReadOnlySet<int> occupied, bool eligible, DateOnly today, TimeOnly now)
    {
        var mapped = schedule.TimeSlots.OrderBy(t => t.StartTime).Select(t =>
        {
            var expired = schedule.WorkDate < today || schedule.WorkDate == today && t.StartTime <= now;
            var booked = occupied.Contains(t.Id);
            return new TimeSlotDto(t.Id, schedule.Id, t.StartTime, t.EndTime, t.IsBlocked, t.BlockReason, booked, expired,
                ScheduleRules.Status(booked, expired, t.IsBlocked, eligible), Convert.ToBase64String(t.RowVersion));
        }).ToArray();
        return new(new(schedule.Id, schedule.DoctorId, schedule.Doctor.User.FullName, schedule.WorkDate, schedule.IsActive, mapped.Length,
            mapped.Count(t => t.Status == "Available"), mapped.Count(t => t.IsBooked), mapped.Count(t => t.IsBlocked),
            mapped.Count(t => t.IsExpired), Convert.ToBase64String(schedule.RowVersion)), schedule.Note, schedule.CreatedAt, schedule.UpdatedAt, mapped);
    }
}
