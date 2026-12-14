using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.DTOs.Dashboard;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace BookingCare.API.Controllers;
[ApiController,EnableRateLimiting("auth"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class DashboardController(IDashboardService dashboard):ControllerBase
{
    [HttpGet("api/admin/dashboard"),Authorize(Policy=PolicyNames.AdminOnly)]
    public async Task<ActionResult<DashboardDto>> Admin([FromQuery]DashboardQuery query,CancellationToken ct)=>Ok(await dashboard.GetAsync(AppointmentActor.Admin,query,ct));
    [HttpGet("api/doctor/dashboard"),Authorize(Policy=PolicyNames.DoctorOnly)]
    public async Task<ActionResult<DashboardDto>> Doctor([FromQuery]DashboardQuery query,CancellationToken ct)=>Ok(await dashboard.GetAsync(AppointmentActor.Doctor,query,ct));
    [HttpGet("api/patient/dashboard"),Authorize(Policy=PolicyNames.PatientOnly)]
    public async Task<ActionResult<DashboardDto>> Patient([FromQuery]DashboardQuery query,CancellationToken ct)=>Ok(await dashboard.GetAsync(AppointmentActor.Patient,query,ct));
}
