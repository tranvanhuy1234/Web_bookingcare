using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Common.Pagination;
using BookingCare.API.Models;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/doctors/{doctorId:int}"),AllowAnonymous,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class PublicReviewsController(IReviewService reviews,IRatingService ratings):ControllerBase
{
    [HttpGet("reviews")] public async Task<ActionResult<PagedResult<PublicReviewDto>>> List(int doctorId,[FromQuery]ReviewListQuery query,CancellationToken ct)=>Ok(await reviews.GetPublishedReviewsAsync(doctorId,query.ToQuery(),ct));
    [HttpGet("rating-summary")] public async Task<ActionResult<DoctorRatingSummaryDto>> Summary(int doctorId,CancellationToken ct)=>Ok(await ratings.GetDoctorRatingSummaryAsync(doctorId,ct));
}
