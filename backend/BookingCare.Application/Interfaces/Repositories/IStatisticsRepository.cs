using BookingCare.Application.Models.Statistics;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IStatisticsRepository
{
    Task<BookingCare.Application.DTOs.Dashboard.DashboardData> GetDashboardAsync(BookingCare.Application.DTOs.Dashboard.DashboardScope scope,
        DateOnly from,DateOnly to,DateOnly today,TimeOnly now,DateTime utcNow,CancellationToken ct=default);
    Task<int> CountPatientsAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<int> CountDoctorsAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
    Task<int> CountAppointmentsAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentStatusCount>> GetAppointmentsByStatusAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentDateCount>> GetAppointmentsByPeriodAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentSpecialtyCount>> GetAppointmentsBySpecialtyAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
