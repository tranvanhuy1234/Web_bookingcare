using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IRefreshTokenRepository : IAddRepository<RefreshToken>, IUpdateRepository<RefreshToken>
{
    Task<RefreshToken?> GetByIdAsync(long id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(int userId, DateTime utcNow, int limit = 100, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PagedResult<RefreshToken>> GetByFamilyIdAsync(Guid familyId, PaginationParams pagination, bool tracking = false, CancellationToken cancellationToken = default);
}
