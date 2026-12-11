using BookingCare.API.Models;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/admin/patients"),Authorize(Policy=PolicyNames.AdminOnly)]
public sealed class AdminPatientsController(IPatientService patients) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery]PatientListQuery query,CancellationToken ct)=>Ok(await patients.SearchAsync(query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await patients.GetAsync(id,ct));
    [HttpPost] public async Task<IActionResult> Create(CreatePatientRequest request,CancellationToken ct)
    { var result=await patients.CreateAsync(request,ct);return CreatedAtAction(nameof(Detail),new{id=result.Id},result); }
    [HttpPost("from-user/{userId:int}")] public async Task<IActionResult> FromUser(int userId,UpdatePatientRequest request,CancellationToken ct)
    { var result=await patients.FromUserAsync(userId,request,ct);return CreatedAtAction(nameof(Detail),new{id=result.Id},result); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id,UpdatePatientRequest request,CancellationToken ct)
    { await patients.UpdateAsync(id,request,ct);return NoContent(); }
    [HttpPatch("{id:int}/activate")] public async Task<IActionResult> Activate(int id,CancellationToken ct)
    { await patients.ChangeStateAsync(id,true,ct);return NoContent(); }
    [HttpPatch("{id:int}/deactivate")] public async Task<IActionResult> Deactivate(int id,CancellationToken ct)
    { await patients.ChangeStateAsync(id,false,ct);return NoContent(); }
}

