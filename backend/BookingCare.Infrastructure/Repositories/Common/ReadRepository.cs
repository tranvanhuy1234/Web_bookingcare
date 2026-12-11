using System.Linq.Expressions;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Domain.Common;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories.Common;

public class ReadRepository<TEntity, TKey>(AppDbContext context) : IReadRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : struct, IEquatable<TKey>
{
    protected AppDbContext Context { get; } = context;
    protected virtual IQueryable<TEntity> Source => Context.Set<TEntity>();
    protected IQueryable<TEntity> Query(bool tracking = false) => tracking ? Source.AsTracking() : Source.AsNoTracking();

    public Task<TEntity?> GetByIdAsync(TKey id, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).FirstOrDefaultAsync(x => x.Id.Equals(id), cancellationToken);

    public async Task<IReadOnlyList<TEntity>> GetAllAsync(bool tracking = false, CancellationToken cancellationToken = default) =>
        await Query(tracking).OrderBy(x => x.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, bool tracking = false, CancellationToken cancellationToken = default) =>
        await Query(tracking).Where(predicate).OrderBy(x => x.Id).ToListAsync(cancellationToken);

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).Where(predicate).OrderBy(x => x.Id).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default) =>
        (predicate is null ? Query() : Query().Where(predicate)).AnyAsync(cancellationToken);

    public Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default) =>
        (predicate is null ? Query() : Query().Where(predicate)).CountAsync(cancellationToken);

    public Task<PagedResult<TEntity>> GetPagedAsync(PaginationParams pagination, Expression<Func<TEntity, bool>>? predicate = null, bool tracking = false, CancellationToken cancellationToken = default)
    {
        var query = predicate is null ? Query(tracking) : Query(tracking).Where(predicate);
        return QueryPaging.PageAsync(query.OrderBy(x => x.Id), pagination, cancellationToken);
    }
}
