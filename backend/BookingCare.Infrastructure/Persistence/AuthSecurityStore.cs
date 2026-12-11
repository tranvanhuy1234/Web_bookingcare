using BookingCare.Application.DTOs.Auth.Responses;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Persistence;

public sealed class AuthSecurityStore(AppDbContext context, BookingCare.Application.Common.AuthSettings settings) : IAuthSecurityStore
{
    public bool IsUniqueConflict(Exception exception) =>
        exception is DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } };

    public Task LockUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null) throw new InvalidOperationException("Security lock cần transaction đang hoạt động.");
        var resource = $"BookingCare:Auth:User:{userId}";
        return context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
            IF @result < 0 THROW 51000, 'Authentication lock unavailable', 1;
            """, cancellationToken);
    }
    public Task RevokeUserSessionsAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        context.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAt, utcNow), cancellationToken);
    public Task RevokeFamilyAsync(int userId, Guid familyId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        context.RefreshTokens.Where(x => x.UserId == userId && x.TokenFamilyId == familyId && x.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAt, utcNow), cancellationToken);
    public Task RevokeResetTokensAsync(int userId, DateTime utcNow, long? exceptId = null, CancellationToken cancellationToken = default) =>
        context.PasswordResetTokens.Where(x => x.UserId == userId && x.UsedAt == null && x.RevokedAt == null && (!exceptId.HasValue || x.Id != exceptId))
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAt, utcNow), cancellationToken);
    public Task<SessionState?> GetSessionStateAsync(int userId, Guid familyId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        context.RefreshTokens.AsNoTracking().Where(x => x.UserId == userId && x.TokenFamilyId == familyId)
            .GroupBy(x => x.TokenFamilyId).Select(group => new SessionState(group.Min(x => x.CreatedAt),
                group.Max(x => x.ExpiresAt), group.Any(x => x.RevokedAt == null && x.ExpiresAt > utcNow)))
            .SingleOrDefaultAsync(cancellationToken);
    public async Task<IReadOnlyList<SessionDto>> GetSessionsAsync(int userId, Guid currentFamily, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        // Thu gọn trước khi materialize: một row/family, không trả từng token rotation.
        var cutoff = utcNow.AddDays(-settings.SessionMaximumDays);
        var sessions = await context.RefreshTokens.AsNoTracking().Where(x => x.UserId == userId)
            .GroupBy(x => x.TokenFamilyId).Where(group => group.Min(x => x.CreatedAt) > cutoff && group.Any(x => x.RevokedAt == null && x.ExpiresAt > utcNow))
            .OrderByDescending(group => group.Min(x => x.CreatedAt)).ThenBy(group => group.Key).Take(100)
            .Select(group => new SessionDto(group.Key,
                group.OrderBy(x => x.Id).Select(x => x.UserAgent).FirstOrDefault(),
                group.Min(x => x.CreatedAt), group.Max(x => x.ExpiresAt), group.Key == currentFamily)).ToListAsync(cancellationToken);
        return sessions.Select(session => session with
        {
            CreatedAt = DateTime.SpecifyKind(session.CreatedAt, DateTimeKind.Utc),
            ExpiresAt = DateTime.SpecifyKind(new[] { session.ExpiresAt, session.CreatedAt.AddDays(settings.SessionMaximumDays) }.Min(), DateTimeKind.Utc)
        }).ToArray();
    }
}
