using Microsoft.AspNetCore.Mvc;

namespace BookingCare.API.Controllers;

[ApiController]
[Microsoft.AspNetCore.Authorization.AllowAnonymous]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { status = "Healthy", message = "BookingCare API is running" });
    }
}
