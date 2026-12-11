using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IUserRepository : IAddRepository<User>, IUpdateRepository<User>
{
    Task LockAdministrationAsync(CancellationToken ct = default);
    Task<int> CountEligibleAdminsAsync(DateTime now, CancellationToken ct = default);
    Task<bool> HasPendingAppointmentsAsync(int userId, string? role = null, CancellationToken ct = default);
    Task<bool> HasProfileAsync(int userId, string role, CancellationToken ct = default);
    Task<bool> AvatarReferencedAsync(string url, CancellationToken ct = default);
    Task<PagedResult<BookingCare.Application.DTOs.Users.UserListItemDto>> SearchManagementAsync(UserQuery query, DateTime now, CancellationToken ct = default);
    Task<BookingCare.Application.DTOs.Users.UserDetailDto?> GetDetailAsync(int id, DateTime now, CancellationToken ct = default);
    Task<User?> GetByIdAsync(int id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<User?> GetWithRolesAsync(int id, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<UserSummary>> SearchAsync(UserQuery query, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, int? excludeId = null, CancellationToken cancellationToken = default);
    Task AddRoleAsync(UserRole userRole, CancellationToken cancellationToken = default);
    void RemoveRole(UserRole userRole);
}
