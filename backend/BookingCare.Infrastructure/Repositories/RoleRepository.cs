using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class RoleRepository(AppDbContext context) : ReadRepository<Role, int>(context), IRoleRepository
{
    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken ct = default) =>
        await Query().OrderBy(x => x.Id).ToListAsync(ct);
    public Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
        Query().SingleOrDefaultAsync(x => x.Name == name, cancellationToken);

    public async Task<IReadOnlyList<Role>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default) =>
        await Query().Where(x => x.UserRoles.Any(r => r.UserId == userId)).OrderBy(x => x.Id).ToListAsync(cancellationToken);
}
