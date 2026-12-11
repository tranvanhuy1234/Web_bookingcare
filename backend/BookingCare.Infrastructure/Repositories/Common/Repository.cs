using BookingCare.Application.Interfaces.Repositories.Common;
using BookingCare.Domain.Common;
using BookingCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories.Common;

/// <summary>CRUD vật lý chỉ dùng khi hợp đồng entity cho phép; không đăng ký open generic trong DI.</summary>
public class Repository<TEntity, TKey>(AppDbContext context)
    : EntityRepository<TEntity, TKey>(context), IRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
    where TKey : struct, IEquatable<TKey>
{
    public void Remove(TEntity entity) => Context.Entry(entity).State = EntityState.Deleted;
    public void RemoveRange(IEnumerable<TEntity> entities)
    {
        foreach (var entity in entities) Remove(entity);
    }
}
