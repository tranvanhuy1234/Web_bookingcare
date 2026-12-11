using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IDoctorScheduleRepository : IAddRepository<DoctorSchedule>, IUpdateRepository<DoctorSchedule>
{
    Task LockAsync(int id, CancellationToken ct = default);
    Task<DoctorSchedule?> GetWithTimeSlotsAsync(int id, bool tracking = false, CancellationToken ct = default);
    Task<IReadOnlyList<DateOnly>> GetExistingDatesAsync(int doctorId, IReadOnlyList<DateOnly> dates, CancellationToken ct = default);
    Task<PagedResult<BookingCare.Application.DTOs.Schedules.ScheduleDto>> SearchManagementAsync(ScheduleQueryParams query, DateOnly today, TimeOnly now, CancellationToken ct = default);
    Task<bool> HasPendingAppointmentsAsync(int scheduleId, CancellationToken ct = default);
    Task<IReadOnlyList<BookingCare.Application.DTOs.Schedules.AvailableDateDto>> AvailableDatesAsync(int doctorId, DateOnly from, DateOnly to, DateOnly today, TimeOnly now, CancellationToken ct = default);
    void ExpectVersion(DoctorSchedule schedule, byte[] version);
    Task<DoctorSchedule?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<DoctorSchedule?> GetByDoctorAndDateAsync(int doctorId, DateOnly workDate, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<DoctorSchedule>> GetByDoctorIdAsync(int doctorId, PaginationParams pagination, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<PagedResult<DoctorSchedule>> GetByDateRangeAsync(int doctorId, DateOnly from, DateOnly to, PaginationParams pagination, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<bool> ScheduleExistsAsync(int doctorId, DateOnly workDate, int? excludeId = null, CancellationToken cancellationToken = default);
}
