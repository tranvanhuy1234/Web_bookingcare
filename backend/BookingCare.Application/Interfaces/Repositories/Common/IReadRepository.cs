using System.Linq.Expressions;
using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Common;

namespace BookingCare.Application.Interfaces.Repositories.Common;

public interface IReadRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : struct, IEquatable<TKey>
{
    Task<TEntity?> GetByIdAsync(TKey id, bool tracking = false, CancellationToken cancellationToken = default);
    // Chỉ dành cho danh mục nhỏ. Dùng specific repository cho tập dữ liệu lớn.
    Task<IReadOnlyList<TEntity>> GetAllAsync(bool tracking = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, bool tracking = false, CancellationToken cancellationToken = default);
    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, bool tracking = false, CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);
    Task<PagedResult<TEntity>> GetPagedAsync(PaginationParams pagination, Expression<Func<TEntity, bool>>? predicate = null, bool tracking = false, CancellationToken cancellationToken = default);
}
