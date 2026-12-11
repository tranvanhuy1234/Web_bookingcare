using BookingCare.Application.DTOs.Roles;
namespace BookingCare.Application.Interfaces.Services;
public interface IRoleService
{
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<UserRoleDto>> GetUserRolesAsync(int id, CancellationToken ct = default);
    Task AssignRoleAsync(int id, AssignRoleRequest request, CancellationToken ct = default);
    Task RemoveRoleAsync(int id, int roleId, CancellationToken ct = default);
}

