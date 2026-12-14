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
    // Scope comes from validated current identity/profile in Application, never from a client profile ID.
    private IQueryable<Appointment> DashboardSource(BookingCare.Application.DTOs.Dashboard.DashboardScope scope)
    {
        var rows=context.Appointments.AsNoTracking();
        return scope.Role switch {
            BookingCare.Application.DTOs.Appointments.AppointmentActor.Admin when scope.ProfileId is null=>rows,
            BookingCare.Application.DTOs.Appointments.AppointmentActor.Doctor when scope.ProfileId>0=>rows.Where(a=>a.DoctorId==scope.ProfileId),
            BookingCare.Application.DTOs.Appointments.AppointmentActor.Patient when scope.ProfileId>0=>rows.Where(a=>a.PatientId==scope.ProfileId),
            _=>throw new InvalidOperationException("Invalid dashboard scope.")};
    }
    public async Task<BookingCare.Application.DTOs.Dashboard.DashboardData> GetDashboardAsync(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,
        DateOnly from,DateOnly to,DateOnly today,TimeOnly now,DateTime utcNow,CancellationToken ct=default)
    {
        QueryPaging.DateRange(from,to);
        var scoped=DashboardSource(scope);
        // Await sequentially: one scoped DbContext cannot run concurrent EF operations.
        var status=await DashboardStatuses(scope,from,to).ToListAsync(ct);
        var days=await DashboardDays(scope,from,to).ToListAsync(ct);
        var specialty=await DashboardSpecialties(scope,from,to).ToListAsync(ct);
        var todayCount=await scoped.CountAsync(a=>a.TimeSlot.DoctorSchedule.WorkDate==today,ct);
        var upcoming=await DashboardUpcoming(scope,today,now).ToListAsync(ct);
        BookingCare.Application.DTOs.Dashboard.DashboardCounts? counts=null;
        if(scope.Role==BookingCare.Application.DTOs.Appointments.AppointmentActor.Admin)
        {
            var users=await context.Users.CountAsync(u=>u.IsActive&&!u.IsDeleted&&(u.LockoutEnd==null||u.LockoutEnd<=utcNow),ct);
            var doctors=await context.Doctors.CountAsync(d=>d.IsActive&&!d.IsDeleted&&d.User.IsActive&&!d.User.IsDeleted&&
                (d.User.LockoutEnd==null||d.User.LockoutEnd<=utcNow)&&d.User.UserRoles.Any(r=>r.Role.Name=="Doctor"),ct);
            var patients=await context.Patients.CountAsync(p=>p.IsActive&&p.User.IsActive&&!p.User.IsDeleted&&
                (p.User.LockoutEnd==null||p.User.LockoutEnd<=utcNow)&&p.User.UserRoles.Any(r=>r.Role.Name=="Patient"),ct);
            var specialties=await context.Specialties.CountAsync(s=>s.IsActive&&!s.IsDeleted,ct);
            counts=new(users,doctors,patients,specialties);
        }
        return new(status,days,specialty,upcoming,todayCount,counts);
    }

    private IQueryable<Appointment> DashboardPeriod(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,DateOnly from,DateOnly to)=>
        DashboardSource(scope).Where(a=>a.TimeSlot.DoctorSchedule.WorkDate>=from&&a.TimeSlot.DoctorSchedule.WorkDate<=to);
    private IQueryable<BookingCare.Application.Models.Statistics.AppointmentStatusCount> DashboardStatuses(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,DateOnly from,DateOnly to)=>
        DashboardPeriod(scope,from,to).GroupBy(a=>a.Status).OrderBy(g=>g.Key).Select(g=>new BookingCare.Application.Models.Statistics.AppointmentStatusCount(g.Key,g.Count()));
    private IQueryable<BookingCare.Application.Models.Statistics.AppointmentDateCount> DashboardDays(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,DateOnly from,DateOnly to)=>
        DashboardPeriod(scope,from,to).GroupBy(a=>a.TimeSlot.DoctorSchedule.WorkDate).OrderBy(g=>g.Key).Select(g=>new BookingCare.Application.Models.Statistics.AppointmentDateCount(g.Key,g.Count()));
    private IQueryable<BookingCare.Application.Models.Statistics.AppointmentSpecialtyCount> DashboardSpecialties(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,DateOnly from,DateOnly to)
    {
        var period=DashboardPeriod(scope,from,to);
        return period.GroupBy(a=>new{a.SpecialtyId,a.Specialty.Name}).Select(g=>new{g.Key.SpecialtyId,g.Key.Name,Count=g.Count()})
            .OrderByDescending(g=>g.Count).ThenBy(g=>g.SpecialtyId).Take(10)
            .Select(g=>new BookingCare.Application.Models.Statistics.AppointmentSpecialtyCount(g.SpecialtyId,g.Name,g.Count));
    }
    private IQueryable<BookingCare.Application.DTOs.Dashboard.DashboardUpcoming> DashboardUpcoming(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,DateOnly today,TimeOnly now)
    {
        var scoped=DashboardSource(scope);
        return scoped.Where(a=>(a.Status==AppointmentStatus.Pending||a.Status==AppointmentStatus.Confirmed)&&
            (a.TimeSlot.DoctorSchedule.WorkDate>today||a.TimeSlot.DoctorSchedule.WorkDate==today&&a.TimeSlot.StartTime>now))
            .OrderBy(a=>a.TimeSlot.DoctorSchedule.WorkDate).ThenBy(a=>a.TimeSlot.StartTime).ThenBy(a=>a.Id).Take(5)
            .Select(a=>new BookingCare.Application.DTOs.Dashboard.DashboardUpcoming(a.Id,a.AppointmentCode,a.TimeSlot.DoctorSchedule.WorkDate,
                a.TimeSlot.StartTime,a.TimeSlot.EndTime,a.Status,a.Specialty.Name));
    }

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
