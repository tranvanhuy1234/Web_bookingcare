using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Dashboard;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Users;
namespace BookingCare.Application.Services.Dashboard;
public sealed class DashboardService(IStatisticsRepository statistics,IDoctorRepository doctors,IPatientRepository patients,
    UserManagementGuard guard,ScheduleClock clock,TimeProvider time,ScheduleOptions options):IDashboardService
{
    public async Task<DashboardDto> GetAsync(AppointmentActor role,DashboardQuery query,CancellationToken ct=default)
    {
        if(!Enum.IsDefined(role))throw new ForbiddenException();
        var user=await guard.CurrentAsync(ct);
        if(!user.UserRoles.Any(r=>r.Role.Name==role.ToString()))throw new ForbiddenException();
        int? profileId=null;
        if(role==AppointmentActor.Doctor)
        {
            var d=await doctors.GetByUserIdAsync(user.Id,cancellationToken:ct);
            if(d is null||d.Id<=0||d.IsDeleted)throw new ForbiddenException("Không có hồ sơ bác sĩ hợp lệ.","DASHBOARD_PROFILE_REQUIRED");
            profileId=d.Id; // Inactive profiles retain read-only historical statistics.
        }
        if(role==AppointmentActor.Patient)
        {
            var p=await patients.GetByUserIdAsync(user.Id,cancellationToken:ct);
            if(p is null||p.Id<=0)throw new ForbiddenException("Không có hồ sơ bệnh nhân hợp lệ.","DASHBOARD_PROFILE_REQUIRED");
            profileId=p.Id;
        }
        var local=clock.Now;var to=query.ToDate??local.Date;
        if(to.DayNumber<29&&query.FromDate is null)throw new ValidationException("Khoảng ngày ngoài giới hạn.","INVALID_DASHBOARD_DATE_RANGE");
        var from=query.FromDate??to.AddDays(-29);
        if(from==DateOnly.MinValue||to==DateOnly.MaxValue||from>to||to.DayNumber-from.DayNumber>=366)
            throw new ValidationException("Chọn khoảng ngày hợp lệ, tối đa 366 ngày.","INVALID_DASHBOARD_DATE_RANGE");
        var group=query.GroupBy?.ToLowerInvariant();
        if(group is not ("day" or "month"))throw new ValidationException("Chỉ nhóm theo ngày hoặc tháng.","INVALID_DASHBOARD_GROUP");
        var data=await statistics.GetDashboardAsync(new(role,profileId),from,to,local.Date,local.Time,time.GetUtcNow().UtcDateTime,ct);
        var status=Enum.GetValues<Domain.Enums.AppointmentStatus>().Select(s=>new Models.Statistics.AppointmentStatusCount(s,data.Statuses.Where(x=>x.Status==s).Sum(x=>x.Count))).ToArray();
        int Count(Domain.Enums.AppointmentStatus s)=>status.Single(x=>x.Status==s).Count;
        var total=status.Sum(x=>x.Count);var completed=Count(Domain.Enums.AppointmentStatus.Completed);
        var summary=new DashboardSummary(total,Count(Domain.Enums.AppointmentStatus.Pending),Count(Domain.Enums.AppointmentStatus.Confirmed),completed,
            Count(Domain.Enums.AppointmentStatus.Cancelled),Count(Domain.Enums.AppointmentStatus.Rejected),Count(Domain.Enums.AppointmentStatus.NoShow),Count(Domain.Enums.AppointmentStatus.Rescheduled),
            total==0?0:Math.Round(100m*completed/total,2));
        var first=group=="month"?new DateOnly(from.Year,from.Month,1):from;
        var points=new List<DashboardPoint>();
        for(var date=first;date<=to;)
        {
            points.Add(new(date,data.Days.Where(x=>group=="month"?x.WorkDate.Year==date.Year&&x.WorkDate.Month==date.Month:x.WorkDate==date).Sum(x=>x.Count)));
            if(group=="month"&&date.Year==9999&&date.Month==12)break;
            date=group=="month"?date.AddMonths(1):date.AddDays(1);
        }
        return new(role.ToString(),from,to,group,local.Date,options.ClinicTimeZone,time.GetUtcNow().UtcDateTime,summary,status,points,
            data.Specialties,data.Upcoming,data.TodayAppointments,role==AppointmentActor.Admin?data.Counts:null);
    }
}
