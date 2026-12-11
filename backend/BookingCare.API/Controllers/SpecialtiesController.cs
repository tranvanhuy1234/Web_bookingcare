using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;

[ApiController,Route("api/specialties"),AllowAnonymous]
public sealed class SpecialtiesController(ISpecialtyService specialties) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] SpecialtyQueryParams query,CancellationToken ct) =>
        Ok(await specialties.GetPublicSpecialtiesAsync(query,ct));
    [HttpGet("{slug}")]
    public async Task<IActionResult> Detail(string slug,CancellationToken ct) =>
        Ok(await specialties.GetBySlugAsync(slug,ct));
}

