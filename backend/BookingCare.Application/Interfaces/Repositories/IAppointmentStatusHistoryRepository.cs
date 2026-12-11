using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IAppointmentStatusHistoryRepository : IAddRepository<AppointmentStatusHistory>
{
    Task<PagedResult<BookingCare.Application.DTOs.Appointments.AppointmentHistoryDto>> GetTimelineAsync(int id, PaginationParams pagination, CancellationToken ct = default);
    Task<PagedResult<AppointmentStatusHistory>> GetByAppointmentIdAsync(int appointmentId, PaginationParams pagination, CancellationToken cancellationToken = default);
}
