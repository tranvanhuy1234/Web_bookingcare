using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;

namespace BookingCare.Application.Interfaces.Repositories;

public interface IPasswordResetTokenRepository : IAddRepository<PasswordResetToken>, IUpdateRepository<PasswordResetToken>
{
    Task<PasswordResetToken?> GetByIdAsync(long id, bool tracking = false, CancellationToken cancellationToken = default);
    Task<PasswordResetToken?> GetByTokenHashAsync(string tokenHash, bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PasswordResetToken>> GetActiveByUserIdAsync(int userId, DateTime utcNow, int limit = 100, bool tracking = false, CancellationToken cancellationToken = default);
}
