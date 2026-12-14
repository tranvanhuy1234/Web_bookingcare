using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Dashboard;
namespace BookingCare.Application.Interfaces.Services;
public interface IDashboardService
{
    Task<DashboardDto> GetAsync(AppointmentActor role,DashboardQuery query,CancellationToken ct=default);
}
