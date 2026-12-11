namespace BookingCare.Application.DTOs.Roles;
public sealed record AssignRoleRequest(int RoleId);
public sealed record RoleDto(int Id, string Name, string? Description);
public sealed record UserRoleDto(int RoleId, string RoleName, DateTime AssignedAt, int? AssignedByUserId);

