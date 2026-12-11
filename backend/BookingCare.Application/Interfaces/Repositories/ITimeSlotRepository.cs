using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface ITimeSlotRepository : IAddRepository<TimeSlot>, IUpdateRepository<TimeSlot>
{
    Task<IReadOnlyList<int>> OccupiedIdsAsync(int scheduleId, CancellationToken ct = default);
    Task<IReadOnlyList<BookingCare.Application.DTOs.Schedules.AvailableTimeSlotDto>> AvailableAsync(int doctorId, DateOnly date, DateOnly today, TimeOnly now, CancellationToken ct = default);
    void ExpectVersion(TimeSlot slot, byte[] version);
    void DeleteUnused(TimeSlot slot);
    Task<TimeSlot?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeSlot>> GetByScheduleIdAsync(int scheduleId, bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimeSlot>> GetAvailableSlotsAsync(int doctorId, DateOnly workDate, CancellationToken cancellationToken = default);
    Task<TimeSlot?> GetWithScheduleAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<bool> HasAppointmentsAsync(int timeSlotId, CancellationToken cancellationToken = default);
}
