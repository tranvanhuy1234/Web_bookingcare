using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/patients"),Authorize(Policy=PolicyNames.PatientOnly)]
public sealed class PatientsController(IPatientService patients) : ControllerBase
{
    [HttpGet("me")] public async Task<IActionResult> Me(CancellationToken ct)=>Ok(await patients.MeAsync(ct));
    [HttpPut("me")] public async Task<IActionResult> Update(UpdatePatientRequest request,CancellationToken ct)
    { await patients.UpdateMeAsync(request,ct);return NoContent(); }
}

