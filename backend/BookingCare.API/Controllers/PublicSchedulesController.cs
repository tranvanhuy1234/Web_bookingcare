using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;

[ApiController, Route("api/doctors/{doctorId:int}")]
public sealed class PublicSchedulesController(IScheduleService schedules) : ControllerBase
{
    [HttpGet("available-dates"), AllowAnonymous]
    public async Task<IActionResult> Dates(int doctorId, [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken ct) =>
        Ok(await schedules.AvailableDatesAsync(doctorId, fromDate, toDate, ct));
    [HttpGet("available-slots"), AllowAnonymous]
    public async Task<IActionResult> Slots(int doctorId, [FromQuery] DateOnly date, CancellationToken ct) =>
        Ok(await schedules.AvailableSlotsAsync(doctorId, date, ct));
}
