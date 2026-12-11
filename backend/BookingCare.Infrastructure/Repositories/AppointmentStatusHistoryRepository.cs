using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class AppointmentStatusHistoryRepository(AppDbContext context)
    : AppendRepository<AppointmentStatusHistory>(context), IAppointmentStatusHistoryRepository
{
    public Task<PagedResult<BookingCare.Application.DTOs.Appointments.AppointmentHistoryDto>> GetTimelineAsync(int id, PaginationParams pagination, CancellationToken ct = default) =>
        QueryPaging.PageAsync(Context.AppointmentStatusHistories.AsNoTracking().Where(h=>h.AppointmentId==id).OrderBy(h=>h.ChangedAt).ThenBy(h=>h.Id),
            h=>new BookingCare.Application.DTOs.Appointments.AppointmentHistoryDto(h.Id,h.OldStatus,h.NewStatus,h.ChangedAt,
                h.ChangedByUser==null?"Hệ thống":h.ChangedByUser.UserRoles.Any(r=>r.Role.Name=="Admin")?"Quản trị viên":h.ChangedByUser.FullName,h.Note),pagination,ct);
    public Task<PagedResult<AppointmentStatusHistory>> GetByAppointmentIdAsync(int appointmentId, PaginationParams pagination, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Context.AppointmentStatusHistories.AsNoTracking().Where(x => x.AppointmentId == appointmentId)
            .OrderBy(x => x.ChangedAt).ThenBy(x => x.Id), pagination, cancellationToken);
}
