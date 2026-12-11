using BookingCare.Application.Common.Pagination;
using BookingCare.API.Models;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/doctors")]
public sealed class DoctorsController(IDoctorService doctors) : ControllerBase
{
    [HttpGet,AllowAnonymous] public async Task<ActionResult<PagedResult<DoctorDto>>> List([FromQuery]DoctorListQuery query,CancellationToken ct)=>Ok(await doctors.GetPublicAsync(query.ToQuery(),ct));
    [HttpGet("{id:int}"),AllowAnonymous] public async Task<ActionResult<DoctorDto>> Detail(int id,CancellationToken ct)=>Ok(await doctors.GetPublicAsync(id,ct));
    [HttpGet("me"),Authorize(Policy=PolicyNames.DoctorOnly)] public async Task<IActionResult> Me(CancellationToken ct)=>Ok(await doctors.MeAsync(ct));
    [HttpPatch("me/biography"),Authorize(Policy=PolicyNames.DoctorOnly)] public async Task<IActionResult> Biography(UpdateDoctorBiographyRequest request,CancellationToken ct)
    { await doctors.UpdateBiographyAsync(request,ct);return NoContent(); }
}

