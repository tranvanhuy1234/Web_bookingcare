using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.AuditLogs;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/admin/audit-logs"),Authorize(Policy=PolicyNames.AdminOnly),EnableRateLimiting("auth"),
 ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class AuditLogsController(IAuditLogService audit):ControllerBase
{
    [HttpGet]public async Task<ActionResult<PagedResult<AuditLogDto>>> List([FromQuery]AuditLogQueryParams query,CancellationToken ct)=>Ok(await audit.GetAuditLogsAsync(query,ct));
    [HttpGet("{id:long}")]public async Task<ActionResult<AuditLogDetailDto>> Detail(long id,CancellationToken ct)=>Ok(await audit.GetAuditLogByIdAsync(id,ct));
}
