using BookingCare.Application.Common;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Dashboard;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Application.Models.Statistics;
using BookingCare.Application.Options;
using BookingCare.Application.Services.Dashboard;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Tests.UnitTests.Schedules;
namespace BookingCare.Tests.UnitTests.Dashboard;
public sealed class DashboardServiceTests
{
    private sealed class Harness
    {
        public FixedClock Clock=new(){Value=DateTimeOffset.Parse("2026-12-10T18:00:00Z")};
        public DashboardScope? Scope;public DateOnly From,To,Today;public TimeOnly Now;public User? User;public Doctor? Doctor=new(){Id=21,UserId=10};public Patient? Patient=new(){Id=11,UserId=10};
        public DashboardData Data=new([],[],[],[],0,new(4,2,1,3));public int Calls;public DashboardService Service;
        public Harness(string role="Admin")
        {
            User=new(){Id=10,IsActive=true,UserRoles=[new(){Role=new(){Name=role}}]};
            var stats=InterfaceFake.Create<IStatisticsRepository>(out var s);s.Calls["GetDashboardAsync"]=a=>{Calls++;Scope=(DashboardScope)a[0]!;From=(DateOnly)a[1]!;To=(DateOnly)a[2]!;Today=(DateOnly)a[3]!;Now=(TimeOnly)a[4]!;return Task.FromResult(Data);};
            var doctors=InterfaceFake.Create<IDoctorRepository>(out var d);d.Calls["GetByUserIdAsync"]=a=>{Assert.Equal(10,a[0]);return Task.FromResult(Doctor);};
            var patients=InterfaceFake.Create<IPatientRepository>(out var p);p.Calls["GetByUserIdAsync"]=a=>{Assert.Equal(10,a[0]);return Task.FromResult(Patient);};
            var users=InterfaceFake.Create<IUserRepository>(out var u);u.Calls["GetWithRolesAsync"]=_=>Task.FromResult(User);
            var current=InterfaceFake.Create<ICurrentUserService>(out var c);c.Calls["get_UserId"]=_=>(int?)10;var security=InterfaceFake.Create<IAuthSecurityStore>(out _);
            var options=new ScheduleOptions();Service=new(stats,doctors,patients,new(users,security,current),new(Clock,options),Clock,options);
        }
    }
    [Theory][InlineData("Admin",null)][InlineData("Doctor",21)][InlineData("Patient",11)]
    public async Task Role_scopes_are_derived_only_from_current_user(string role,int? profileId)
    {
        var h=new Harness(role);var actor=Enum.Parse<AppointmentActor>(role);var dto=await h.Service.GetAsync(actor,new());
        Assert.Equal(new DashboardScope(actor,profileId),h.Scope);Assert.Equal(role,dto.Role);Assert.Equal(1,h.Calls);
        if(role!="Admin")Assert.Null(dto.Counts);else Assert.NotNull(dto.Counts);
    }
    [Fact]public async Task Default_period_uses_clinic_day_and_thirty_inclusive_days()
    {
        var h=new Harness();var dto=await h.Service.GetAsync(AppointmentActor.Admin,new());
        Assert.Equal(new DateOnly(2026,12,11),dto.Today);Assert.Equal(new TimeOnly(1,0),h.Now);Assert.Equal(new DateOnly(2026,11,12),dto.FromDate);
        Assert.Equal(30,dto.Trend.Count);Assert.All(dto.Trend,p=>Assert.Equal(0,p.Count));Assert.Equal("Asia/Ho_Chi_Minh",dto.TimeZone);
    }
    [Fact]public async Task All_seven_statuses_and_zero_counts_are_returned_without_fake_data()
    {
        var h=new Harness();var dto=await h.Service.GetAsync(AppointmentActor.Admin,new());
        Assert.Equal(7,dto.ByStatus.Count);Assert.Equal(0,dto.Summary.TotalAppointments);Assert.Equal(0,dto.Summary.CompletionRate);Assert.Empty(dto.Upcoming);
    }
    [Fact]public async Task Summary_counts_all_rows_and_completion_rate_is_completed_over_total()
    {
        var h=new Harness();h.Data=h.Data with{Statuses=[new(AppointmentStatus.Completed,2),new(AppointmentStatus.Cancelled,1),new(AppointmentStatus.Rescheduled,1),new(AppointmentStatus.Pending,2)]};
        var d=await h.Service.GetAsync(AppointmentActor.Admin,new());
        Assert.Equal(6,d.Summary.TotalAppointments);Assert.Equal(33.33m,d.Summary.CompletionRate);Assert.Equal(1,d.Summary.Rescheduled);Assert.Equal(1,d.Summary.Cancelled);
    }
    [Fact]public async Task Trend_fills_missing_days_and_groups_months_only_within_selected_range()
    {
        var h=new Harness();h.Data=h.Data with{Days=[new(new(2026,11,30),2),new(new(2026,12,2),3)]};
        var d=await h.Service.GetAsync(AppointmentActor.Admin,new(new(2026,11,29),new(2026,12,3),"month"));
        Assert.Equal(new[]{new DashboardPoint(new(2026,11,1),2),new(new(2026,12,1),3)},d.Trend);
        var daily=await h.Service.GetAsync(AppointmentActor.Admin,new(new(2026,11,29),new(2026,12,3)));
        Assert.Equal(new[]{0,2,0,3,0},daily.Trend.Select(p=>p.Count));
    }
    [Theory][InlineData("Doctor","Admin")][InlineData("Patient","Admin")][InlineData("Admin","Doctor")][InlineData("Patient","Doctor")]
    public async Task Wrong_role_never_reaches_statistics_repository(string actual,string requested)
    {
        var h=new Harness(actual);await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.GetAsync(Enum.Parse<AppointmentActor>(requested),new()));Assert.Equal(0,h.Calls);
    }
    [Theory][InlineData("missing")][InlineData("inactive")][InlineData("deleted")][InlineData("locked")]
    public async Task Ineligible_account_cannot_read_dashboard(string kind)
    {
        var h=new Harness();if(kind=="missing")h.User=null;else if(kind=="inactive")h.User!.IsActive=false;else if(kind=="deleted")h.User!.IsDeleted=true;else h.User!.LockoutEnd=DateTime.UtcNow.AddDays(1);
        await Assert.ThrowsAsync<UnauthorizedException>(()=>h.Service.GetAsync(AppointmentActor.Admin,new()));Assert.Equal(0,h.Calls);
    }
    [Theory][InlineData("Doctor")][InlineData("Patient")]
    public async Task Missing_profile_denied_and_inactive_profile_can_read_its_history(string role)
    {
        var h=new Harness(role);if(role=="Doctor")h.Doctor=null;else h.Patient=null;
        await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.GetAsync(Enum.Parse<AppointmentActor>(role),new()));
        if(role=="Doctor")h.Doctor=new(){Id=21,UserId=10,IsActive=false};else h.Patient=new(){Id=11,UserId=10,IsActive=false};
        await h.Service.GetAsync(Enum.Parse<AppointmentActor>(role),new());Assert.NotNull(h.Scope?.ProfileId);
    }
    [Fact]public async Task Soft_deleted_doctor_profile_is_denied()
    {
        var h=new Harness("Doctor");h.Doctor!.IsDeleted=true;await Assert.ThrowsAsync<ForbiddenException>(()=>h.Service.GetAsync(AppointmentActor.Doctor,new()));
    }
    [Theory][InlineData("reversed")][InlineData("tooLong")][InlineData("min")][InlineData("max")][InlineData("underflow")][InlineData("group")]
    public async Task Invalid_range_or_group_has_validation_error(string kind)
    {
        var h=new Harness();var q=kind switch{
            "reversed"=>new DashboardQuery(new(2026,12,11),new(2026,12,10)),
            "tooLong"=>new(new(2025,1,1),new(2026,1,2)),"min"=>new(DateOnly.MinValue,new(1,1,30)),
            "max"=>new(new(9999,12,1),DateOnly.MaxValue),"underflow"=>new(null,DateOnly.MinValue),_=>new(GroupBy:"sql;DROP")};
        await Assert.ThrowsAsync<ValidationException>(()=>h.Service.GetAsync(AppointmentActor.Admin,q));Assert.Equal(0,h.Calls);
    }
    [Theory][InlineData(1)][InlineData(366)]
    public async Task Inclusive_range_boundaries_are_accepted(int days)
    {
        var h=new Harness();var from=new DateOnly(2026,1,1);var d=await h.Service.GetAsync(AppointmentActor.Admin,new(from,from.AddDays(days-1)));Assert.Equal(days,d.Trend.Count);
    }
    [Fact]public async Task Final_supported_month_does_not_overflow()
    {
        var h=new Harness();var dto=await h.Service.GetAsync(AppointmentActor.Admin,new(new(9999,12,1),new(9999,12,30),"month"));Assert.Single(dto.Trend);
    }
}
