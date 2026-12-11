using BookingCare.API.Models;
using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Profiles;
using BookingCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/admin/doctors"),Authorize(Policy=PolicyNames.AdminOnly)]
public sealed class AdminDoctorsController(IDoctorService doctors) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery]DoctorListQuery query,CancellationToken ct)=>Ok(await doctors.GetAdminAsync(query.ToQuery(),ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await doctors.GetAdminAsync(id,ct));
    [HttpPost] public async Task<IActionResult> Create(CreateDoctorRequest request,CancellationToken ct)
    { var result=await doctors.CreateAsync(request,ct);return CreatedAtAction(nameof(Detail),new{id=result.Id},result); }
    [HttpPost("from-user/{userId:int}")] public async Task<IActionResult> FromUser(int userId,CreateDoctorFromUserRequest request,CancellationToken ct)
    { var result=await doctors.FromUserAsync(userId,request,ct);return CreatedAtAction(nameof(Detail),new{id=result.Id},result); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id,DoctorFields request,CancellationToken ct)
    { await doctors.UpdateAsync(id,request,ct);return NoContent(); }
    [HttpPatch("{id:int}/activate")] public async Task<IActionResult> Activate(int id,CancellationToken ct)
    { await doctors.ChangeStateAsync(id,"activate",ct);return NoContent(); }
    [HttpPatch("{id:int}/deactivate")] public async Task<IActionResult> Deactivate(int id,CancellationToken ct)
    { await doctors.ChangeStateAsync(id,"deactivate",ct);return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id,CancellationToken ct)
    { await doctors.ChangeStateAsync(id,"delete",ct);return NoContent(); }
    [HttpPatch("{id:int}/restore")] public async Task<IActionResult> Restore(int id,CancellationToken ct)
    { await doctors.ChangeStateAsync(id,"restore",ct);return NoContent(); }
    [HttpGet("{id:int}/specialties")] public async Task<IActionResult> Specialties(int id,CancellationToken ct)=>Ok(await doctors.SpecialtiesAsync(id,ct));
    [HttpPost("{id:int}/specialties")] public async Task<IActionResult> Assign(int id,AssignDoctorSpecialtyRequest request,CancellationToken ct)
    { await doctors.ChangeSpecialtyAsync(id,request.SpecialtyId,"assign",ct);return StatusCode(201); }
    [HttpDelete("{id:int}/specialties/{specialtyId:int}")] public async Task<IActionResult> Remove(int id,int specialtyId,CancellationToken ct)
    { await doctors.ChangeSpecialtyAsync(id,specialtyId,"remove",ct);return NoContent(); }
    [HttpPatch("{id:int}/specialties/{specialtyId:int}/primary")] public async Task<IActionResult> Primary(int id,int specialtyId,CancellationToken ct)
    { await doctors.ChangeSpecialtyAsync(id,specialtyId,"primary",ct);return NoContent(); }
}

