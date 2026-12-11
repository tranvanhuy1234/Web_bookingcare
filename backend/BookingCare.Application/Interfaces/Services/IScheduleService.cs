using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Schedules;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Services;

public interface IScheduleService
{
    Task<PagedResult<ScheduleDto>> ListAsync(bool admin, ScheduleQueryParams query, CancellationToken ct = default);
    Task<ScheduleDetailDto> DetailAsync(bool admin, int id, CancellationToken ct = default);
    Task<ScheduleDetailDto> CreateAsync(bool admin, int? doctorId, CreateScheduleRequest request, CancellationToken ct = default);
    Task<BatchScheduleResultDto> BatchAsync(bool admin, int? doctorId, CreateBatchSchedulesRequest request, CancellationToken ct = default);
    Task<ScheduleDetailDto> UpdateAsync(bool admin, int id, UpdateScheduleRequest request, CancellationToken ct = default);
    Task<ScheduleDetailDto> StatusAsync(bool admin, int id, UpdateScheduleStatusRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<AvailableDateDto>> AvailableDatesAsync(int doctorId, DateOnly? fromDate, DateOnly? toDate, CancellationToken ct = default);
    Task<IReadOnlyList<AvailableTimeSlotDto>> AvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default);
}
