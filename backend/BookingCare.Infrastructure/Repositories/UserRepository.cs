using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;
using BookingCare.Application.DTOs.Users;

namespace BookingCare.Infrastructure.Repositories;

public sealed class UserRepository(AppDbContext context) : EntityRepository<User, int>(context), IUserRepository
{
    public Task LockAdministrationAsync(CancellationToken ct = default)
    {
        if (Context.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        return Context.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource='BookingCare:Administration', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
            IF @result < 0 THROW 51000, 'Administration lock unavailable', 1;
            """, ct);
    }
    public Task<int> CountEligibleAdminsAsync(DateTime now, CancellationToken ct = default) =>
        Context.Users.CountAsync(u => u.IsActive && !u.IsDeleted &&
            (u.LockoutEnd == null || u.LockoutEnd <= now) && u.UserRoles.Any(r => r.Role.Name == "Admin"), ct);
    public Task<bool> HasPendingAppointmentsAsync(int userId, string? role = null, CancellationToken ct = default) =>
        Context.Appointments.AnyAsync(a => (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed) &&
            ((role == null || role == "Doctor") && a.Doctor.UserId == userId ||
             (role == null || role == "Patient") && a.Patient.UserId == userId), ct);
    public Task<bool> HasProfileAsync(int userId, string role, CancellationToken ct = default) =>
        role == "Doctor" ? Context.Doctors.AnyAsync(d => d.UserId == userId && !d.IsDeleted && d.IsActive, ct)
        : Context.Patients.AnyAsync(p => p.UserId == userId && p.IsActive, ct);
    public Task<bool> AvatarReferencedAsync(string url, CancellationToken ct = default) =>
        Context.Users.AnyAsync(u => u.AvatarUrl == url, ct);
    private static System.Linq.Expressions.Expression<Func<User, UserListItemDto>> ManagementProjection(DateTime now) =>
        u => new UserListItemDto(u.Id,u.FullName,u.Email,u.PhoneNumber,u.AvatarUrl,
            u.UserRoles.OrderBy(r=>r.RoleId).Select(r=>r.Role.Name).ToList(),u.IsActive,u.IsEmailVerified,
            u.LockoutEnd != null && u.LockoutEnd > now,u.IsDeleted,u.CreatedAt,u.LastLoginAt);
    public async Task<PagedResult<UserListItemDto>> SearchManagementAsync(UserQuery q, DateTime now, CancellationToken ct = default)
    {
        var source = Context.Users.AsNoTracking().Where(u => u.IsDeleted == q.IsDeleted);
        if (!string.IsNullOrWhiteSpace(q.Term))
            source = source.Where(u => u.FullName.Contains(q.Term) || u.Email.Contains(q.Term) || u.PhoneNumber != null && u.PhoneNumber.Contains(q.Term));
        if (q.RoleId.HasValue) source = source.Where(u=>u.UserRoles.Any(r=>r.RoleId==q.RoleId));
        if (q.IsActive.HasValue) source = source.Where(u=>u.IsActive==q.IsActive);
        if (q.IsLocked.HasValue) source = source.Where(u=>(u.LockoutEnd!=null && u.LockoutEnd>now)==q.IsLocked);
        if (q.FromDate.HasValue) source = source.Where(u=>u.CreatedAt>=q.FromDate);
        if (q.ToDate.HasValue) source = source.Where(u=>u.CreatedAt<=q.ToDate);
        var count = await source.CountAsync(ct);
        var desc = q.SortDirection.Equals("DESC",StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<User> sorted = q.SortBy.ToLowerInvariant() switch {
            "id" => desc ? source.OrderByDescending(u=>u.Id) : source.OrderBy(u=>u.Id),
            "fullname" => desc ? source.OrderByDescending(u=>u.FullName) : source.OrderBy(u=>u.FullName),
            "email" => desc ? source.OrderByDescending(u=>u.Email) : source.OrderBy(u=>u.Email),
            "lastloginat" => desc ? source.OrderByDescending(u=>u.LastLoginAt) : source.OrderBy(u=>u.LastLoginAt),
            _ => desc ? source.OrderByDescending(u=>u.CreatedAt) : source.OrderBy(u=>u.CreatedAt)
        };
        sorted = desc ? sorted.ThenByDescending(u=>u.Id) : sorted.ThenBy(u=>u.Id);
        var items = await sorted.Skip((q.Pagination.PageNumber-1)*q.Pagination.PageSize).Take(q.Pagination.PageSize)
            .Select(ManagementProjection(now)).ToListAsync(ct);
        return new(items,q.Pagination,count);
    }
    public async Task<UserDetailDto?> GetDetailAsync(int id, DateTime now, CancellationToken ct = default)
    {
        var account = await Context.Users.AsNoTracking().Where(u=>u.Id==id).Select(ManagementProjection(now)).SingleOrDefaultAsync(ct);
        if (account is null) return null;
        return await Context.Users.AsNoTracking().Where(u=>u.Id==id)
            .Select(u=>new UserDetailDto(account,u.FailedLoginAttempts,u.LockoutEnd,u.UpdatedAt,u.DeletedAt,u.Doctor!=null,u.Patient!=null)).SingleAsync(ct);
    }
    protected override IQueryable<User> Source => Context.Users.Where(x => !x.IsDeleted);
    private IQueryable<User> Users(bool includeDeleted, bool tracking) =>
        (tracking ? Context.Users.AsTracking() : Context.Users.AsNoTracking()).Where(x => includeDeleted || !x.IsDeleted);

    // Tham số đã được chuẩn hóa bởi caller; repository không tự chuẩn hóa email.
    public Task<User?> GetByEmailAsync(string normalizedEmail, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        GetByNormalizedEmailAsync(normalizedEmail, includeDeleted, tracking, cancellationToken);

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        Users(includeDeleted, tracking).SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<User?> GetWithRolesAsync(int id, bool includeDeleted = false, bool tracking = false, CancellationToken cancellationToken = default) =>
        Users(includeDeleted, tracking).Include(x => x.UserRoles).ThenInclude(x => x.Role).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PagedResult<UserSummary>> SearchAsync(UserQuery query, CancellationToken cancellationToken = default)
    {
        var users = Users(query.IncludeDeleted, false);
        if (!string.IsNullOrWhiteSpace(query.Term)) users = users.Where(x => x.FullName.Contains(query.Term) || x.Email.Contains(query.Term));
        if (query.IsActive.HasValue) users = users.Where(x => x.IsActive == query.IsActive.Value);
        if (query.Role is not null) users = users.Where(x => x.UserRoles.Any(r => r.Role.Name == query.Role));
        return QueryPaging.PageAsync(users.OrderBy(x => x.FullName).ThenBy(x => x.Id),
            x => new UserSummary(x.Id, x.FullName, x.Email, x.IsActive, x.IsDeleted), query.Pagination, cancellationToken);
    }

    public Task<bool> EmailExistsAsync(string normalizedEmail, int? excludeId = null, CancellationToken cancellationToken = default) =>
        Context.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail && (!excludeId.HasValue || x.Id != excludeId.Value), cancellationToken);

    public async Task AddRoleAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Context.UserRoles.AddAsync(userRole, cancellationToken);
    }

    public void RemoveRole(UserRole userRole) => Context.Entry(userRole).State = EntityState.Deleted;
}
