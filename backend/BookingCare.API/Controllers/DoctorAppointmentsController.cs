using BookingCare.API.Models;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[ApiController,Route("api/doctor/appointments"),Authorize(Policy=PolicyNames.DoctorOnly)]
public sealed class DoctorAppointmentsController(IAppointmentService service):ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] DoctorAppointmentListQuery query,CancellationToken ct)=>Ok(await service.ListAsync(AppointmentActor.Doctor,query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await service.DetailAsync(AppointmentActor.Doctor,id,ct));
    [HttpGet("{id:int}/history")] public async Task<IActionResult> History(int id,[FromQuery]AppointmentPageQuery query,CancellationToken ct)=>Ok(await service.HistoryAsync(AppointmentActor.Doctor,id,query.Pagination(),ct));
    [HttpPatch("{id:int}/confirm")] public async Task<IActionResult> confirm(int id,AppointmentVersionRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Doctor,id,"confirm",request.RowVersion,null,ct));
    [HttpPatch("{id:int}/reject")] public async Task<IActionResult> reject(int id,RejectAppointmentRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Doctor,id,"reject",request.RowVersion,request.Reason,ct));
    [HttpPatch("{id:int}/cancel")] public async Task<IActionResult> cancel(int id,CancelAppointmentRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Doctor,id,"cancel",request.RowVersion,request.CancellationReason,ct));
    [HttpPatch("{id:int}/complete")] public async Task<IActionResult> complete(int id,AppointmentVersionRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Doctor,id,"complete",request.RowVersion,null,ct));
    [HttpPatch("{id:int}/no-show")] public async Task<IActionResult> noshow(int id,AppointmentVersionRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Doctor,id,"no-show",request.RowVersion,null,ct));
}
