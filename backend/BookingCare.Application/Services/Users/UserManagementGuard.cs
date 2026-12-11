using BookingCare.Application.Constants;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Security;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Users;
public sealed class UserManagementGuard(IUserRepository users, IAuthSecurityStore security, ICurrentUserService current)
{
    public int CurrentId => current.UserId ?? throw new UnauthorizedException();
    public async Task<User> CurrentAsync(CancellationToken ct)
    {
        var u = await users.GetWithRolesAsync(CurrentId, false, false, ct);
        if (u is null || !Eligible(u)) throw new UnauthorizedException();
        return u;
    }
    public static bool Eligible(User u) => u.IsActive && !u.IsDeleted && (u.LockoutEnd is null || u.LockoutEnd <= DateTime.UtcNow);
    public async Task AdminAsync(CancellationToken ct)
    {
        var u = await CurrentAsync(ct);
        if (!u.UserRoles.Any(r=>r.Role.Name==RoleNames.Admin)) throw new ForbiddenException();
    }
    // Every management transaction: global lock, then distinct account locks in ascending order.
    // Authentication takes only one account lock, so it never inverts this order.
    public async Task LockAsync(int target, CancellationToken ct)
    {
        await users.LockAdministrationAsync(ct);
        foreach (var id in new[]{CurrentId,target}.Distinct().Order())
            await security.LockUserAsync(id,ct);
        await AdminAsync(ct); // Recheck after waiting: caller may have been disabled by another admin.
    }
    public async Task<User> TargetAsync(int id, bool allowDeleted, CancellationToken ct)
    {
        var u = await users.GetWithRolesAsync(id,true,true,ct) ?? throw new NotFoundException("Không tìm thấy tài khoản.","USER_NOT_FOUND");
        if (u.IsDeleted && !allowDeleted) throw new ConflictException("Cần khôi phục tài khoản trước.","USER_DELETED");
        return u;
    }
    public async Task ProtectAdminAsync(User u, CancellationToken ct)
    {
        if (Eligible(u) && u.UserRoles.Any(r=>r.Role.Name==RoleNames.Admin) &&
            await users.CountEligibleAdminsAsync(DateTime.UtcNow,ct)<=1)
            throw new ConflictException("Phải giữ ít nhất một Admin đủ điều kiện.","LAST_ADMIN_PROTECTED");
    }
    public async Task CheckAppointmentsAsync(int id, string? role, CancellationToken ct)
    {
        if (await users.HasPendingAppointmentsAsync(id,role,ct))
            throw new ConflictException("Tài khoản còn lịch hẹn chờ xử lý.","USER_HAS_PENDING_APPOINTMENTS");
    }
}

