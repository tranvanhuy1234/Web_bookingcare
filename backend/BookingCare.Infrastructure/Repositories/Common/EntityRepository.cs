using System.Linq.Expressions;
using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Domain.Common;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories.Common;

/// <summary>Khả năng thêm/sửa độc lập với xóa; chỉ theo dõi root khi Update.</summary>
public class EntityRepository<TEntity, TKey>(AppDbContext context)
    : ReadRepository<TEntity, TKey>(context), IAddRepository<TEntity>, IUpdateRepository<TEntity>
    where TEntity : BaseEntity<TKey>
    where TKey : struct, IEquatable<TKey>
{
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

    public void Update(TEntity entity, params Expression<Func<TEntity, object?>>[] properties)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var entry = Context.Entry(entity);
        if (entry.State is EntityState.Added or EntityState.Deleted)
            throw new InvalidOperationException("Update cần entity đang tồn tại.");
        if (entry.State == EntityState.Detached && properties.Length == 0)
            throw new ArgumentException("Entity detached phải chỉ rõ scalar property được cập nhật.", nameof(properties));

        var selected = properties.Select(expression => entry.Property(expression)).ToArray();
        if (selected.Any(property => property.Metadata.IsPrimaryKey() || property.Metadata.IsConcurrencyToken ||
                                     property.Metadata.Name == "CreatedAt"))
            throw new ArgumentException("Không cập nhật key, CreatedAt hoặc concurrency token qua Update.", nameof(properties));
        if (entry.State == EntityState.Detached) { Context.AuditUnknownOriginals.Add(entity); entry.State = EntityState.Unchanged; }
        foreach (var property in selected) property.IsModified = true;
        Context.ChangeTracker.DetectChanges();
    }

    public void UpdateRange(IEnumerable<TEntity> entities, params Expression<Func<TEntity, object?>>[] properties)
    {
        foreach (var entity in entities) Update(entity, properties);
    }
}
