using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class DoctorScheduleRepository(AppDbContext context) : EntityRepository<DoctorSchedule, int>(context), IDoctorScheduleRepository
{
    public Task LockAsync(int id, CancellationToken ct = default)
    {
        if (Context.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        var resource = $"BookingCare:Schedule:{id}";
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @result<0 THROW 51000,'Schedule lock unavailable',1;
            """, ct);
    }
    public void ExpectVersion(DoctorSchedule schedule, byte[] version) => Context.Entry(schedule).Property(s => s.RowVersion).OriginalValue = version;
    public Task<DoctorSchedule?> GetWithTimeSlotsAsync(int id, bool tracking = false, CancellationToken ct = default) =>
        Query(tracking).Include(s => s.TimeSlots).Include(s => s.Doctor).ThenInclude(d => d.User).SingleOrDefaultAsync(s => s.Id == id, ct);
    public async Task<IReadOnlyList<DateOnly>> GetExistingDatesAsync(int doctorId, IReadOnlyList<DateOnly> dates, CancellationToken ct = default) =>
        await Query().Where(s => s.DoctorId == doctorId && dates.Contains(s.WorkDate)).Select(s => s.WorkDate).Order().ToListAsync(ct);
    public Task<bool> HasPendingAppointmentsAsync(int scheduleId, CancellationToken ct = default) =>
        Context.Appointments.AnyAsync(a => a.TimeSlot.DoctorScheduleId == scheduleId &&
            (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed), ct);

    public async Task<PagedResult<BookingCare.Application.DTOs.Schedules.ScheduleDto>> SearchManagementAsync(ScheduleQueryParams q, DateOnly today, TimeOnly now, CancellationToken ct = default)
    {
        var eligible = Context.Doctors.Where(DoctorRepository.PublicEligible).Select(d => d.Id);
        var source = Query().Where(s => s.WorkDate >= q.FromDate && s.WorkDate <= q.ToDate);
        if (q.DoctorId.HasValue) source = source.Where(s => s.DoctorId == q.DoctorId);
        if (q.SpecialtyId.HasValue) source = source.Where(s => s.Doctor.DoctorSpecialties.Any(l => l.SpecialtyId == q.SpecialtyId && l.IsActive && l.Specialty.IsActive && !l.Specialty.IsDeleted));
        if (q.IsActive.HasValue) source = source.Where(s => s.IsActive == q.IsActive);
        if (!string.IsNullOrWhiteSpace(q.Keyword)) source = source.Where(s => s.Doctor.User.FullName.Contains(q.Keyword));
        var desc = q.SortDirection == "DESC";
        IOrderedQueryable<DoctorSchedule> sorted = q.SortBy switch
        {
            "CreatedAt" => desc ? source.OrderByDescending(s => s.CreatedAt) : source.OrderBy(s => s.CreatedAt),
            "DoctorName" => desc ? source.OrderByDescending(s => s.Doctor.User.FullName) : source.OrderBy(s => s.Doctor.User.FullName),
            _ => desc ? source.OrderByDescending(s => s.WorkDate) : source.OrderBy(s => s.WorkDate)
        };
        sorted = desc ? sorted.ThenByDescending(s => s.Id) : sorted.ThenBy(s => s.Id);
        var total = await source.CountAsync(ct);
        var rows = await sorted.Skip(q.Pagination.Skip).Take(q.Pagination.PageSize).Select(s => new
        {
            s.Id, s.DoctorId, Name = s.Doctor.User.FullName, s.WorkDate, s.IsActive, s.RowVersion,
            Total = s.TimeSlots.Count,
            Available = s.TimeSlots.Count(t => s.IsActive && eligible.Contains(s.DoctorId) && !t.IsBlocked &&
                (s.WorkDate > today || s.WorkDate == today && t.StartTime > now) &&
                !t.Appointments.Any(a => AppointmentStates.Occupying.Contains(a.Status))),
            Booked = s.TimeSlots.Count(t => t.Appointments.Any(a => AppointmentStates.Occupying.Contains(a.Status))),
            Blocked = s.TimeSlots.Count(t => t.IsBlocked),
            Expired = s.TimeSlots.Count(t => s.WorkDate < today || s.WorkDate == today && t.StartTime <= now)
        }).ToListAsync(ct);
        return new(rows.Select(s => new BookingCare.Application.DTOs.Schedules.ScheduleDto(s.Id, s.DoctorId, s.Name, s.WorkDate,
            s.IsActive, s.Total, s.Available, s.Booked, s.Blocked, s.Expired, Convert.ToBase64String(s.RowVersion))).ToArray(), q.Pagination, total);
    }

    public async Task<IReadOnlyList<BookingCare.Application.DTOs.Schedules.AvailableDateDto>> AvailableDatesAsync(int doctorId, DateOnly from, DateOnly to, DateOnly today, TimeOnly now, CancellationToken ct = default)
    {
        var eligible = Context.Doctors.Where(DoctorRepository.PublicEligible).Select(d => d.Id);
        return await Query().Where(s => s.DoctorId == doctorId && eligible.Contains(s.DoctorId) && s.IsActive && s.WorkDate >= from && s.WorkDate <= to)
            .Select(s => new { s.WorkDate, Count = s.TimeSlots.Count(t => !t.IsBlocked && (s.WorkDate > today || s.WorkDate == today && t.StartTime > now) &&
                    !t.Appointments.Any(a => AppointmentStates.Occupying.Contains(a.Status))) })
            .Where(s => s.Count > 0).OrderBy(s => s.WorkDate)
            .Select(s => new BookingCare.Application.DTOs.Schedules.AvailableDateDto(s.WorkDate, s.Count)).ToListAsync(ct);
    }

    public Task<DoctorSchedule?> GetByDoctorAndDateAsync(int doctorId, DateOnly workDate, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).SingleOrDefaultAsync(x => x.DoctorId == doctorId && x.WorkDate == workDate, cancellationToken);

    public Task<PagedResult<DoctorSchedule>> GetByDoctorIdAsync(int doctorId, PaginationParams pagination, bool activeOnly = true, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Query().Where(x => x.DoctorId == doctorId && (!activeOnly || x.IsActive))
            .OrderBy(x => x.WorkDate).ThenBy(x => x.Id), pagination, cancellationToken);

    public Task<PagedResult<DoctorSchedule>> GetByDateRangeAsync(int doctorId, DateOnly from, DateOnly to, PaginationParams pagination, bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        QueryPaging.DateRange(from, to);
        return QueryPaging.PageAsync(Query().Where(x => x.DoctorId == doctorId && x.WorkDate >= from && x.WorkDate <= to && (!activeOnly || x.IsActive))
            .OrderBy(x => x.WorkDate).ThenBy(x => x.Id), pagination, cancellationToken);
    }

    public Task<bool> ScheduleExistsAsync(int doctorId, DateOnly workDate, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Query().AnyAsync(x => x.DoctorId == doctorId && x.WorkDate == workDate && (!excludeId.HasValue || x.Id != excludeId.Value), cancellationToken);
}
