using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Models.Statistics;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.DTOs.Dashboard;
public sealed record DashboardQuery(DateOnly? FromDate=null,DateOnly? ToDate=null,string GroupBy="day");
public sealed record DashboardScope(AppointmentActor Role,int? ProfileId);
public sealed record DashboardCounts(int ActiveUsers,int ActiveDoctors,int ActivePatients,int ActiveSpecialties);
public sealed record DashboardUpcoming(int Id,string AppointmentCode,DateOnly WorkDate,TimeOnly StartTime,TimeOnly EndTime,AppointmentStatus Status,string SpecialtyName);
public sealed record DashboardData(IReadOnlyList<AppointmentStatusCount> Statuses,IReadOnlyList<AppointmentDateCount> Days,
    IReadOnlyList<AppointmentSpecialtyCount> Specialties,IReadOnlyList<DashboardUpcoming> Upcoming,int TodayAppointments,DashboardCounts? Counts);
public sealed record DashboardSummary(int TotalAppointments,int Pending,int Confirmed,int Completed,int Cancelled,int Rejected,int NoShow,int Rescheduled,decimal CompletionRate);
public sealed record DashboardPoint(DateOnly Date,int Count);
public sealed record DashboardDto(string Role,DateOnly FromDate,DateOnly ToDate,string GroupBy,DateOnly Today,string TimeZone,DateTime GeneratedAtUtc,
    DashboardSummary Summary,IReadOnlyList<AppointmentStatusCount> ByStatus,IReadOnlyList<DashboardPoint> Trend,
    IReadOnlyList<AppointmentSpecialtyCount> BySpecialty,IReadOnlyList<DashboardUpcoming> Upcoming,int TodayAppointments,DashboardCounts? Counts);
