using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Users;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Interfaces.Storage;
using BookingCare.Application.Mappings;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Models.Storage;
using BookingCare.Application.Validators.Users;
using Microsoft.Extensions.Logging;
namespace BookingCare.Application.Services.Users;
public sealed class UserService(IUserRepository users, IUnitOfWork work, IAuthSecurityStore security,
    UserManagementGuard guard, IFileStorageService files, ILogger<UserService> logger) : IUserService
{
    public async Task<UserProfileDto> GetCurrentProfileAsync(CancellationToken ct=default) => UserMappings.Profile(await guard.CurrentAsync(ct));
    public async Task<UserProfileDto> UpdateCurrentProfileAsync(UpdateProfileRequest request,CancellationToken ct=default)
    {
        UpdateProfileValidator.Validate(request);
        await guard.CurrentAsync(ct);
        var u=await users.GetWithRolesAsync(guard.CurrentId,false,true,ct) ?? throw new UnauthorizedException();
        UserMappings.Apply(u,request);
        users.Update(u,x=>x.FullName,x=>x.PhoneNumber);
        await work.SaveChangesAsync(ct);
        return await GetCurrentProfileAsync(ct);
    }
    public async Task<PagedResult<UserListItemDto>> GetUsersAsync(UserQuery query,CancellationToken ct=default)
    { await guard.AdminAsync(ct); UserQueryParamsValidator.Validate(query); return await users.SearchManagementAsync(query,DateTime.UtcNow,ct); }
    public async Task<UserDetailDto> GetUserByIdAsync(int id,CancellationToken ct=default)
    { await guard.AdminAsync(ct); return await users.GetDetailAsync(id,DateTime.UtcNow,ct) ?? throw new NotFoundException("Không tìm thấy tài khoản.","USER_NOT_FOUND"); }
    public async Task UpdateUserAsync(int id,UpdateUserRequest request,CancellationToken ct=default)
    {
        UpdateProfileValidator.Validate(request); await guard.AdminAsync(ct);
        var u=await users.GetWithRolesAsync(id,true,true,ct) ?? throw new NotFoundException();
        if(u.IsDeleted) throw new ConflictException("Cần khôi phục tài khoản trước.","USER_DELETED");
        UserMappings.Apply(u,request); users.Update(u,x=>x.FullName,x=>x.PhoneNumber);
        await work.SaveChangesAsync(ct);
    }
    public Task ActivateUserAsync(int id,CancellationToken ct=default)=>Change(id,"activate",ct);
    public Task DeactivateUserAsync(int id,CancellationToken ct=default)=>Change(id,"deactivate",ct);
    public Task UnlockUserAsync(int id,CancellationToken ct=default)=>Change(id,"unlock",ct);
    public Task SoftDeleteUserAsync(int id,CancellationToken ct=default)=>Change(id,"delete",ct);
    public Task RestoreUserAsync(int id,CancellationToken ct=default)=>Change(id,"restore",ct);
    private async Task Change(int id,string action,CancellationToken ct)
    {
        await guard.AdminAsync(ct); await work.BeginTransactionAsync(cancellationToken:ct);
        try {
            await guard.LockAsync(id,ct);
            var u=await guard.TargetAsync(id,action is "delete" or "restore",ct);
            if(action is "delete" or "deactivate") {
                if(id==guard.CurrentId) throw new ConflictException("Không thể vô hiệu hóa hoặc xóa chính mình.",action=="delete"?"CANNOT_DELETE_SELF":"CANNOT_DEACTIVATE_SELF");
                await guard.ProtectAdminAsync(u,ct); await guard.CheckAppointmentsAsync(id,null,ct);
                u.IsActive=false;
                if(action=="delete" && !u.IsDeleted) { u.IsDeleted=true; u.DeletedAt=DateTime.UtcNow; }
                await security.RevokeUserSessionsAsync(id,DateTime.UtcNow,ct);
                await security.RevokeResetTokensAsync(id,DateTime.UtcNow,cancellationToken:ct);
            } else if(action=="activate") u.IsActive=true;
            else if(action=="unlock") { u.FailedLoginAttempts=0; u.LockoutEnd=null; }
            else if(action=="restore" && u.IsDeleted) { u.IsDeleted=false; u.DeletedAt=null; u.IsActive=false; }
            await work.SaveChangesAsync(ct); await work.CommitTransactionAsync(ct);
            logger.LogInformation("User management {Action}; Actor={Actor}; Target={Target}",action,guard.CurrentId,id);
        } catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None); throw; }
    }
    public async Task<AvatarResponse> UpdateAvatarAsync(FileUploadRequest request,CancellationToken ct=default)
    {
        await guard.CurrentAsync(ct);
        // Hold the existing account lock through normalization, DB commit, and old-file cleanup.
        // Unique URLs are never reused, preventing another request from referring to a deleted old file.
        await work.BeginTransactionAsync(cancellationToken:ct);
        string? newUrl=null;
        var committed=false;
        var commitAttempted=false;
        try {
            await security.LockUserAsync(guard.CurrentId,ct); await guard.CurrentAsync(ct);
            var u=await guard.TargetAsync(guard.CurrentId,false,ct); var old=u.AvatarUrl;
            newUrl=(await files.UploadAsync(request,ct)).Url; u.AvatarUrl=newUrl;
            await work.SaveChangesAsync(ct); commitAttempted=true; await work.CommitTransactionAsync(ct); committed=true;
            await Cleanup(old);
            return new(newUrl);
        } catch (Exception failure) {
            if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None);
            if(newUrl!=null && !commitAttempted && failure.Data["UnitOfWork.CleanupFailure"] is null) {
                try { await files.DeleteAsync(newUrl,CancellationToken.None); }
                catch { logger.LogWarning("Unreferenced avatar cleanup failed."); }
            }
            // Commit failures can have an unknown outcome. Keep the new file for later reconciliation;
            // never delete a possibly referenced file based on a failed transaction's context.
            if(newUrl!=null && !committed && commitAttempted) logger.LogWarning("Avatar update failed; reconciliation may be required.");
            throw;
        }
    }
    public async Task RemoveAvatarAsync(CancellationToken ct=default)
    {
        await guard.CurrentAsync(ct); await work.BeginTransactionAsync(cancellationToken:ct);
        try {
            await security.LockUserAsync(guard.CurrentId,ct); await guard.CurrentAsync(ct);
            var u=await guard.TargetAsync(guard.CurrentId,false,ct); var old=u.AvatarUrl; u.AvatarUrl=null;
            await work.SaveChangesAsync(ct); await work.CommitTransactionAsync(ct);
            await Cleanup(old);
        } catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None); throw; }
    }
    private async Task Cleanup(string? url)
    {
        if(url==null) return;
        try { if(!await users.AvatarReferencedAsync(url,CancellationToken.None)) await files.DeleteAsync(url,CancellationToken.None); }
        catch { logger.LogWarning("Avatar cleanup failed; reconciliation required."); }
    }
}

