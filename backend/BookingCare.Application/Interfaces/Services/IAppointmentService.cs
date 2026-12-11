using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Services;
public interface IAppointmentService
{
    Task<AppointmentDto> CreateAsync(CreateAppointmentRequest request, CancellationToken ct = default);
    Task<PagedResult<AppointmentDto>> ListAsync(AppointmentActor actor, AppointmentQueryParams query, CancellationToken ct = default);
    Task<AppointmentDto> DetailAsync(AppointmentActor actor, int id, CancellationToken ct = default);
    Task<PagedResult<AppointmentHistoryDto>> HistoryAsync(AppointmentActor actor, int id, PaginationParams pagination, CancellationToken ct = default);
    Task<AppointmentDto> TransitionAsync(AppointmentActor actor, int id, string action, string rowVersion, string? reason, CancellationToken ct = default);
    Task<AppointmentRescheduleResultDto> RescheduleAsync(AppointmentActor actor, int id, RescheduleAppointmentRequest request, CancellationToken ct = default);
}
