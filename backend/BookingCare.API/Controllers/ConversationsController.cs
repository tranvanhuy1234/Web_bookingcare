using BookingCare.API.Models;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Interfaces.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/chat/conversations"),Authorize(Roles="Patient,Doctor"),EnableRateLimiting("chat"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ConversationsController(IConversationService conversations,IChatRealtimeSender realtime):ControllerBase
{
    [HttpGet("/api/chat/appointments/{id:int}/eligibility")] public async Task<ActionResult<ConversationEligibilityDto>> Eligibility(int id,CancellationToken ct)=>Ok(await conversations.GetEligibilityAsync(id,ct));
    [HttpPost,ProducesResponseType<ConversationDetailDto>(201),ProducesResponseType<ConversationDetailDto>(200)]
    public async Task<ActionResult<ConversationDetailDto>> Create(CreateConversationRequest request,CancellationToken ct)
    {var r=await conversations.CreateOrGetAsync(request.AppointmentId,ct);return r.Created?CreatedAtAction(nameof(Detail),new{id=r.Conversation.Conversation.Id},r.Conversation):Ok(r.Conversation);}
    [HttpGet] public async Task<ActionResult<PagedResult<ConversationDto>>> List([FromQuery]ConversationListQuery query,CancellationToken ct)=>Ok(await conversations.GetMyConversationsAsync(query.ToQuery(),ct));
    [HttpGet("{id:long}")] public async Task<ActionResult<ConversationDetailDto>> Detail(long id,CancellationToken ct)=>Ok(await conversations.GetConversationByIdAsync(id,ct));
    [HttpGet("unread-count")] public async Task<ActionResult<ChatUnreadCountDto>> Unread(CancellationToken ct)=>Ok(await conversations.GetUnreadCountAsync(ct));
    [HttpGet("{id:long}/presence")] public async Task<ActionResult<IReadOnlyList<PresenceDto>>> Presence(long id,CancellationToken ct)=>Ok(await realtime.PresenceAsync(id,ct));
    [HttpPatch("{id:long}/archive")] public Task<IActionResult> Archive(long id,CancellationToken ct)=>Preference(id,"archive",ct);
    [HttpPatch("{id:long}/unarchive")] public Task<IActionResult> Unarchive(long id,CancellationToken ct)=>Preference(id,"unarchive",ct);
    [HttpPatch("{id:long}/mute")] public Task<IActionResult> Mute(long id,CancellationToken ct)=>Preference(id,"mute",ct);
    [HttpPatch("{id:long}/unmute")] public Task<IActionResult> Unmute(long id,CancellationToken ct)=>Preference(id,"unmute",ct);
    private async Task<IActionResult> Preference(long id,string action,CancellationToken ct){await conversations.SetPreferenceAsync(id,action,ct);return NoContent();}
}
