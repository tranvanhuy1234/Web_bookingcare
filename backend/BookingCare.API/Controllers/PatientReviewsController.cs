using BookingCare.Application.Common.Pagination;
using BookingCare.API.Models;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/patient/reviews"),Authorize(Roles="Patient"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class PatientReviewsController(IReviewService reviews):ControllerBase
{
    [HttpGet("/api/patient/appointments/{id:int}/review-eligibility")]
    public async Task<ActionResult<ReviewEligibilityDto>> Eligibility(int id,CancellationToken ct)=>Ok(await reviews.GetReviewEligibilityAsync(id,ct));
    [ProducesResponseType<ReviewDto>(201),ProducesResponseType<ReviewDto>(200)]
    [HttpPost] public async Task<ActionResult<ReviewDto>> Create(CreateReviewRequest request,CancellationToken ct)
    {var r=await reviews.CreateReviewAsync(request,ct);return r.Restored?Ok(r.Review):CreatedAtAction(nameof(Detail),new{id=r.Review.Id},r.Review);}
    [HttpGet] public async Task<ActionResult<PagedResult<ReviewDto>>> List([FromQuery]ReviewListQuery query,CancellationToken ct)=>Ok(await reviews.GetMyReviewsAsync(query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<ReviewDto>> Detail(int id,CancellationToken ct)=>Ok(await reviews.GetMyReviewByIdAsync(id,ct));
    [HttpPut("{id:int}")] public async Task<ActionResult<ReviewDto>> Update(int id,UpdateReviewRequest request,CancellationToken ct)=>Ok(await reviews.UpdateReviewAsync(id,request,ct));
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id,[FromHeader(Name="X-Expected-Version")]string expectedVersion,CancellationToken ct)
    {await reviews.DeleteReviewAsync(id,expectedVersion,ct);return NoContent();}
}
