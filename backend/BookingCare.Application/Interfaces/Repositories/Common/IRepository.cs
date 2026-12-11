using BookingCare.Domain.Common;

namespace BookingCare.Application.Interfaces.Repositories.Common;

public interface IRepository<TEntity, TKey> : IReadRepository<TEntity, TKey>, IWriteRepository<TEntity>
    where TEntity : BaseEntity<TKey>
    where TKey : struct, IEquatable<TKey>;
