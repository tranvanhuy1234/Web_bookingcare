using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Specialties;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Models.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;

[ApiController,Route("api/admin/specialties"),Authorize(Policy=PolicyNames.AdminOnly)]
public sealed class AdminSpecialtiesController(ISpecialtyService specialties) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> List([FromQuery] SpecialtyQueryParams query,CancellationToken ct) =>
        Ok(await specialties.GetSpecialtiesAsync(query,ct));
    [HttpGet("{id:int}")] public async Task<IActionResult> Detail(int id,CancellationToken ct) =>
        Ok(await specialties.GetByIdAsync(id,ct));
    [HttpPost] public async Task<IActionResult> Create(CreateSpecialtyRequest request,CancellationToken ct)
    {
        var result=await specialties.CreateAsync(request,ct);
        return CreatedAtAction(nameof(Detail),new{id=result.Id},result);
    }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id,UpdateSpecialtyRequest request,CancellationToken ct) =>
        Ok(await specialties.UpdateAsync(id,request,ct));
    [HttpPatch("{id:int}/activate")] public async Task<IActionResult> Activate(int id,CancellationToken ct)
    { await specialties.ActivateAsync(id,ct);return NoContent(); }
    [HttpPatch("{id:int}/deactivate")] public async Task<IActionResult> Deactivate(int id,CancellationToken ct)
    { await specialties.DeactivateAsync(id,ct);return NoContent(); }
    [HttpPatch("{id:int}/restore")] public async Task<IActionResult> Restore(int id,CancellationToken ct)
    { await specialties.RestoreAsync(id,ct);return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id,CancellationToken ct)
    { await specialties.SoftDeleteAsync(id,ct);return NoContent(); }
    [HttpPost("{id:int}/image"),Consumes("multipart/form-data"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<IActionResult> Image(int id,IFormFile file,CancellationToken ct)
    {
        await using var stream=file.OpenReadStream();
        return Ok(await specialties.UploadImageAsync(id,new FileUploadRequest(stream,file.FileName,file.Length),ct));
    }
    [HttpDelete("{id:int}/image")] public async Task<IActionResult> RemoveImage(int id,CancellationToken ct)
    { await specialties.RemoveImageAsync(id,ct);return NoContent(); }
}

