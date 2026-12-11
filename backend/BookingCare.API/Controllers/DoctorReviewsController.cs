using BookingCare.Application.Common.Pagination;
using BookingCare.API.Models;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/doctor/reviews"),Authorize(Roles="Doctor"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class DoctorReviewsController(IReviewService reviews,IReviewReplyService replies,IRatingService ratings):ControllerBase
{
    [HttpGet] public async Task<ActionResult<PagedResult<DoctorReviewDto>>> List([FromQuery]ReviewListQuery query,CancellationToken ct)=>Ok(await reviews.GetDoctorReviewsAsync(query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<DoctorReviewDto>> Detail(int id,CancellationToken ct)=>Ok(await reviews.GetDoctorReviewByIdAsync(id,ct));
    [HttpGet("summary")] public async Task<ActionResult<DoctorRatingSummaryDto>> Summary(CancellationToken ct)=>Ok(await ratings.GetDoctorRatingSummaryAsync(null,ct));
    [ProducesResponseType<DoctorReviewDto>(201)]
    [HttpPost("{id:int}/reply")] public async Task<ActionResult<DoctorReviewDto>> CreateReply(int id,ReviewReplyRequest request,CancellationToken ct)=>CreatedAtAction(nameof(Detail),new{id},await replies.CreateReplyAsync(id,request,ct));
    [HttpPut("{id:int}/reply")] public async Task<ActionResult<DoctorReviewDto>> UpdateReply(int id,ReviewReplyRequest request,CancellationToken ct)=>Ok(await replies.UpdateReplyAsync(id,request,ct));
    [HttpDelete("{id:int}/reply")] public async Task<IActionResult> DeleteReply(int id,[FromHeader(Name="X-Expected-Version")]string expectedVersion,CancellationToken ct)
    {await replies.DeleteReplyAsync(id,expectedVersion,ct);return NoContent();}
}
