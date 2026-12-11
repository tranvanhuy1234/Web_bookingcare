using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Infrastructure.Data;

namespace BookingCare.Infrastructure.Repositories.Common;

/// <summary>Không kế thừa CRUD để không xuất hiện Update/Remove trên append-only implementation.</summary>
public class AppendRepository<TEntity>(AppDbContext context) : IAddRepository<TEntity> where TEntity : class
{
    protected AppDbContext Context { get; } = context;
    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Context.Set<TEntity>().AddAsync(entity, cancellationToken);
    }
    public Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Context.Set<TEntity>().AddRangeAsync(entities, cancellationToken);
    }
}
