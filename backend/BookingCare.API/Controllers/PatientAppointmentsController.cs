using BookingCare.API.Models;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
[ApiController,Route("api/patient/appointments"),Authorize(Policy=PolicyNames.PatientOnly)]
public sealed class PatientAppointmentsController(IAppointmentService service):ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] AppointmentListQuery query,CancellationToken ct)=>Ok(await service.ListAsync(AppointmentActor.Patient,query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await service.DetailAsync(AppointmentActor.Patient,id,ct));
    [HttpGet("{id:int}/history")] public async Task<IActionResult> History(int id,[FromQuery]AppointmentPageQuery query,CancellationToken ct)=>Ok(await service.HistoryAsync(AppointmentActor.Patient,id,query.Pagination(),ct));
    [HttpPost] public async Task<IActionResult> Create(CreateAppointmentRequest request,CancellationToken ct)
    {var result=await service.CreateAsync(request,ct);return CreatedAtAction(nameof(Detail),new{id=result.Id},result);}
    [HttpPost("{id:int}/reschedule")] public async Task<IActionResult> Reschedule(int id,RescheduleAppointmentRequest request,CancellationToken ct)
    {var result=await service.RescheduleAsync(AppointmentActor.Patient,id,request,ct);return CreatedAtAction(nameof(Detail),new{id=result.NewAppointment.Id},result);}
    [HttpPatch("{id:int}/cancel")] public async Task<IActionResult> cancel(int id,CancelAppointmentRequest request,CancellationToken ct)=>
        Ok(await service.TransitionAsync(AppointmentActor.Patient,id,"cancel",request.RowVersion,request.CancellationReason,ct));
}
