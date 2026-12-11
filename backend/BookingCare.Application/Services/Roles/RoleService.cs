using BookingCare.Application.Constants;
using BookingCare.Application.DTOs.Roles;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Roles;
public sealed class RoleService(IRoleRepository roles,IUserRepository users,IUnitOfWork work,IAuthSecurityStore security,UserManagementGuard guard) : IRoleService
{
    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct=default)
    { await guard.AdminAsync(ct); return (await roles.GetAllAsync(ct)).Select(r=>new RoleDto(r.Id,r.Name,r.Description)).ToArray(); }
    public async Task<IReadOnlyList<UserRoleDto>> GetUserRolesAsync(int id,CancellationToken ct=default)
    {
        await guard.AdminAsync(ct);
        var u=await users.GetWithRolesAsync(id,true,false,ct) ?? throw new NotFoundException();
        return u.UserRoles.OrderBy(r=>r.RoleId).Select(r=>new UserRoleDto(r.RoleId,r.Role.Name,r.AssignedAt,r.AssignedByUserId)).ToArray();
    }
    public Task AssignRoleAsync(int id,AssignRoleRequest request,CancellationToken ct=default)=>Change(id,request.RoleId,true,ct);
    public Task RemoveRoleAsync(int id,int roleId,CancellationToken ct=default)=>Change(id,roleId,false,ct);
    private async Task Change(int id,int roleId,bool assign,CancellationToken ct)
    {
        if(roleId<=0) throw new ValidationException("RoleId không hợp lệ.");
        await guard.AdminAsync(ct); await work.BeginTransactionAsync(cancellationToken:ct);
        try {
            await guard.LockAsync(id,ct); var u=await guard.TargetAsync(id,false,ct);
            var role=await roles.GetByIdAsync(roleId,cancellationToken:ct) ?? throw new NotFoundException("Không tìm thấy vai trò.","ROLE_NOT_FOUND");
            var existing=u.UserRoles.SingleOrDefault(r=>r.RoleId==roleId);
            if(assign) {
                if(existing!=null) throw new ConflictException("Vai trò đã được gán.","ROLE_ALREADY_ASSIGNED");
                if(role.Name is RoleNames.Doctor or RoleNames.Patient && !await users.HasProfileAsync(id,role.Name,ct))
                    throw new ConflictException("Cần hồ sơ đang hoạt động tương ứng.",role.Name==RoleNames.Doctor?"DOCTOR_PROFILE_REQUIRED":"PATIENT_PROFILE_REQUIRED");
                await users.AddRoleAsync(new UserRole{UserId=id,RoleId=roleId,AssignedAt=DateTime.UtcNow,AssignedByUserId=guard.CurrentId},ct);
            } else {
                if(existing==null) throw new ConflictException("Chưa có vai trò này.","ROLE_NOT_ASSIGNED");
                if(role.Name==RoleNames.Admin && id==guard.CurrentId) throw new ConflictException("Không thể tự thu hồi Admin.","CANNOT_REMOVE_OWN_ADMIN");
                if(u.UserRoles.Count<=1) throw new ConflictException("Phải giữ ít nhất một vai trò.","LAST_ROLE_PROTECTED");
                if(role.Name==RoleNames.Admin) await guard.ProtectAdminAsync(u,ct);
                if(role.Name is RoleNames.Doctor or RoleNames.Patient) await guard.CheckAppointmentsAsync(id,role.Name,ct);
                users.RemoveRole(existing);
            }
            await security.RevokeUserSessionsAsync(id,DateTime.UtcNow,ct);
            await work.SaveChangesAsync(ct); await work.CommitTransactionAsync(ct);
        } catch { if(work.HasActiveTransaction) await work.RollbackTransactionAsync(CancellationToken.None); throw; }
    }
}

