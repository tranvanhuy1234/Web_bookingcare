using BookingCare.Application.Constants;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/roles"),Authorize(Policy=PolicyNames.AdminOnly)]
public sealed class RolesController(IRoleService roles) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List(CancellationToken ct)=>Ok(await roles.GetRolesAsync(ct));
}

