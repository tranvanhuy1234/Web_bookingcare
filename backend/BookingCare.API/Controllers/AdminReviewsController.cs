using BookingCare.Application.Common.Pagination;
using BookingCare.API.Models;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/admin/reviews"),Authorize(Policy="AdminOnly"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class AdminReviewsController(IReviewModerationService reviews):ControllerBase
{
    [HttpGet] public async Task<ActionResult<PagedResult<AdminReviewDto>>> List([FromQuery]ReviewListQuery query,CancellationToken ct)=>Ok(await reviews.GetReviewsAsync(query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<AdminReviewDto>> Detail(int id,CancellationToken ct)=>Ok(await reviews.GetReviewByIdAsync(id,ct));
    [HttpPatch("{id:int}/approve")] public async Task<ActionResult<AdminReviewDto>> Approve(int id,ReviewVersionRequest request,CancellationToken ct)=>Ok(await reviews.ModerateAsync(id,"approve",request.ExpectedVersion,null,ct));
    [HttpPatch("{id:int}/reject")] public async Task<ActionResult<AdminReviewDto>> Reject(int id,ReviewReasonRequest request,CancellationToken ct)=>Ok(await reviews.ModerateAsync(id,"reject",request.ExpectedVersion,request.Reason,ct));
    [HttpPatch("{id:int}/hide")] public async Task<ActionResult<AdminReviewDto>> Hide(int id,ReviewReasonRequest request,CancellationToken ct)=>Ok(await reviews.ModerateAsync(id,"hide",request.ExpectedVersion,request.Reason,ct));
    [HttpPatch("{id:int}/publish")] public async Task<ActionResult<AdminReviewDto>> Publish(int id,ReviewVersionRequest request,CancellationToken ct)=>Ok(await reviews.ModerateAsync(id,"publish",request.ExpectedVersion,null,ct));
}
