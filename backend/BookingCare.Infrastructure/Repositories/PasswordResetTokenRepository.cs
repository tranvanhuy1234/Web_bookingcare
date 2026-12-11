using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class PasswordResetTokenRepository(AppDbContext context) : EntityRepository<PasswordResetToken, long>(context), IPasswordResetTokenRepository
{
    public Task<PasswordResetToken?> GetByTokenHashAsync(string tokenHash, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<PasswordResetToken>> GetActiveByUserIdAsync(int userId, DateTime utcNow, int limit = 100, bool tracking = false, CancellationToken cancellationToken = default)
    {
        QueryPaging.Utc(utcNow);
        return await Query(tracking).Where(x => x.UserId == userId && x.ExpiresAt > utcNow && x.UsedAt == null && x.RevokedAt == null)
            .OrderBy(x => x.ExpiresAt).ThenBy(x => x.Id).Take(QueryPaging.Limit(limit)).ToListAsync(cancellationToken);
    }
}
