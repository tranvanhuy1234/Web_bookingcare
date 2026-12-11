using BookingCare.API.Models;
using BookingCare.Application.Interfaces.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/notifications"),Authorize,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class NotificationsController(INotificationService notifications):ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery]NotificationListQuery query,CancellationToken ct)=>Ok(await notifications.ListAsync(query.ToQuery(),ct));
    [HttpGet("{id:long}")] public async Task<IActionResult> Detail(long id,CancellationToken ct)=>Ok(await notifications.DetailAsync(id,ct));
    [HttpGet("unread-count")] public async Task<IActionResult> Count(CancellationToken ct)=>Ok(await notifications.CountAsync(ct));
    [HttpPatch("{id:long}/read")] public async Task<IActionResult> Read(long id,CancellationToken ct){await notifications.ReadAsync(id,ct);return NoContent();}
    [HttpPatch("read-all")] public async Task<IActionResult> ReadAll(CancellationToken ct){await notifications.ReadAsync(null,ct);return NoContent();}
}
