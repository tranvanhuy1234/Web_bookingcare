using BookingCare.Application.Constants;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Users;
using BookingCare.Application.DTOs.Roles;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Models.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/users"),Authorize]
public sealed class UsersController(IUserService users,IRoleService roles) : ControllerBase
{
    [HttpGet("me")] public async Task<IActionResult> Me(CancellationToken ct)=>Ok(await users.GetCurrentProfileAsync(ct));
    [HttpPut("me")] public async Task<IActionResult> Profile(UpdateProfileRequest request,CancellationToken ct)=>Ok(await users.UpdateCurrentProfileAsync(request,ct));
    [HttpPost("me/avatar"),Consumes("multipart/form-data"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<IActionResult> Avatar(IFormFile file,CancellationToken ct) {
        await using var stream=file.OpenReadStream();
        return Ok(await users.UpdateAvatarAsync(new FileUploadRequest(stream,file.FileName,file.Length),ct));
    }
    [HttpDelete("me/avatar")] public async Task<IActionResult> RemoveAvatar(CancellationToken ct) { await users.RemoveAvatarAsync(ct); return NoContent(); }
    [HttpGet,Authorize(Policy=PolicyNames.AdminOnly)]
    public async Task<IActionResult> List([FromQuery] string? keyword,[FromQuery] int? roleId,[FromQuery] bool? isActive,
        [FromQuery] bool? isLocked,[FromQuery] bool isDeleted=false,
        [FromQuery] DateTime? fromDate=null,[FromQuery] DateTime? toDate=null,[FromQuery] string sortBy="CreatedAt",
        [FromQuery] string sortDirection="DESC",[FromQuery] int pageNumber=1,[FromQuery] int pageSize=10,CancellationToken ct=default) {
        if(pageNumber<1 || pageSize<1 || pageSize>100 || (long)(pageNumber-1)*pageSize>int.MaxValue) return BadRequest(new ProblemDetails{Status=400,Title="Validation",Detail="Phân trang không hợp lệ."});
        return Ok(await users.GetUsersAsync(new UserQuery(new PaginationParams(pageNumber,pageSize),keyword?.Trim(),isActive){
            RoleId=roleId,IsLocked=isLocked,IsDeleted=isDeleted,
            FromDate=fromDate,ToDate=toDate,SortBy=sortBy,SortDirection=sortDirection},ct));
    }
    [HttpGet("{id:int}"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Detail(int id,CancellationToken ct)=>Ok(await users.GetUserByIdAsync(id,ct));
    [HttpPut("{id:int}"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Edit(int id,UpdateUserRequest request,CancellationToken ct) { await users.UpdateUserAsync(id,request,ct); return NoContent(); }
    [HttpPatch("{id:int}/activate"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Activate(int id,CancellationToken ct) { await users.ActivateUserAsync(id,ct); return NoContent(); }
    [HttpPatch("{id:int}/deactivate"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Deactivate(int id,CancellationToken ct) { await users.DeactivateUserAsync(id,ct); return NoContent(); }
    [HttpPatch("{id:int}/unlock"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Unlock(int id,CancellationToken ct) { await users.UnlockUserAsync(id,ct); return NoContent(); }
    [HttpDelete("{id:int}"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Delete(int id,CancellationToken ct) { await users.SoftDeleteUserAsync(id,ct); return NoContent(); }
    [HttpPatch("{id:int}/restore"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Restore(int id,CancellationToken ct) { await users.RestoreUserAsync(id,ct); return NoContent(); }
    [HttpGet("{id:int}/roles"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> UserRoles(int id,CancellationToken ct)=>Ok(await roles.GetUserRolesAsync(id,ct));
    [HttpPost("{id:int}/roles"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Assign(int id,AssignRoleRequest request,CancellationToken ct) { await roles.AssignRoleAsync(id,request,ct); return StatusCode(201); }
    [HttpDelete("{id:int}/roles/{roleId:int}"),Authorize(Policy=PolicyNames.AdminOnly)] public async Task<IActionResult> Remove(int id,int roleId,CancellationToken ct) { await roles.RemoveRoleAsync(id,roleId,ct); return NoContent(); }
}

