using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class StatisticsRepository(AppDbContext context) : IStatisticsRepository
{
    public Task<int> CountPatientsAsync(bool activeOnly = false, CancellationToken cancellationToken = default) =>
        context.Patients.CountAsync(x => !x.User.IsDeleted && (!activeOnly || (x.IsActive && x.User.IsActive)), cancellationToken);
    public Task<int> CountDoctorsAsync(bool activeOnly = false, CancellationToken cancellationToken = default) =>
        context.Doctors.CountAsync(x => !x.IsDeleted && !x.User.IsDeleted && (!activeOnly || (x.IsActive && x.User.IsActive)), cancellationToken);
    public Task<int> CountAppointmentsAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default)
    {
        if (from.HasValue && to.HasValue) QueryPaging.DateRange(from.Value, to.Value);
        return context.Appointments.CountAsync(x => (!from.HasValue || x.TimeSlot.DoctorSchedule.WorkDate >= from) &&
            (!to.HasValue || x.TimeSlot.DoctorSchedule.WorkDate <= to), cancellationToken);
    }

    private IQueryable<Appointment> InPeriod(DateOnly from, DateOnly to)
    {
        QueryPaging.DateRange(from, to);
        return context.Appointments.AsNoTracking().Where(x => x.TimeSlot.DoctorSchedule.WorkDate >= from && x.TimeSlot.DoctorSchedule.WorkDate <= to);
    }

    public async Task<IReadOnlyList<BookingCare.Application.Models.Statistics.AppointmentStatusCount>> GetAppointmentsByStatusAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await InPeriod(from, to).GroupBy(x => x.Status).OrderBy(x => x.Key)
            .Select(x => new BookingCare.Application.Models.Statistics.AppointmentStatusCount(x.Key, x.Count())).ToListAsync(cancellationToken);
    public async Task<IReadOnlyList<BookingCare.Application.Models.Statistics.AppointmentDateCount>> GetAppointmentsByPeriodAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await InPeriod(from, to).GroupBy(x => x.TimeSlot.DoctorSchedule.WorkDate).OrderBy(x => x.Key)
            .Select(x => new BookingCare.Application.Models.Statistics.AppointmentDateCount(x.Key, x.Count())).ToListAsync(cancellationToken);
    public async Task<IReadOnlyList<BookingCare.Application.Models.Statistics.AppointmentSpecialtyCount>> GetAppointmentsBySpecialtyAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await InPeriod(from, to).GroupBy(x => new { x.SpecialtyId, x.Specialty.Name }).OrderBy(x => x.Key.SpecialtyId)
            .Select(x => new BookingCare.Application.Models.Statistics.AppointmentSpecialtyCount(x.Key.SpecialtyId, x.Key.Name, x.Count())).ToListAsync(cancellationToken);
}
