using BookingCare.API.Models;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[ApiController,Route("api/admin/appointments"),Authorize(Policy=PolicyNames.AdminOnly)]
public sealed class AdminAppointmentsController(IAppointmentService service):ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] AdminAppointmentListQuery query,CancellationToken ct)=>Ok(await service.ListAsync(AppointmentActor.Admin,query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await service.DetailAsync(AppointmentActor.Admin,id,ct));
    [HttpGet("{id:int}/history")] public async Task<IActionResult> History(int id,[FromQuery]AppointmentPageQuery query,CancellationToken ct)=>Ok(await service.HistoryAsync(AppointmentActor.Admin,id,query.Pagination(),ct));
    [HttpPost("{id:int}/reschedule")] public async Task<IActionResult> Reschedule(int id,RescheduleAppointmentRequest request,CancellationToken ct)
    {var result=await service.RescheduleAsync(AppointmentActor.Admin,id,request,ct);return CreatedAtAction(nameof(Detail),new{id=result.NewAppointment.Id},result);}
    [HttpPatch("{id:int}/confirm")] public async Task<IActionResult> confirm(int id,AppointmentVersionRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Admin,id,"confirm",request.RowVersion,null,ct));
    [HttpPatch("{id:int}/reject")] public async Task<IActionResult> reject(int id,RejectAppointmentRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Admin,id,"reject",request.RowVersion,request.Reason,ct));
    [HttpPatch("{id:int}/cancel")] public async Task<IActionResult> cancel(int id,CancelAppointmentRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Admin,id,"cancel",request.RowVersion,request.CancellationReason,ct));
    [HttpPatch("{id:int}/complete")] public async Task<IActionResult> complete(int id,AppointmentVersionRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Admin,id,"complete",request.RowVersion,null,ct));
    [HttpPatch("{id:int}/no-show")] public async Task<IActionResult> noshow(int id,AppointmentVersionRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Admin,id,"no-show",request.RowVersion,null,ct));
}
