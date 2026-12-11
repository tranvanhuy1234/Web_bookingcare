namespace BookingCare.Application.Interfaces.Repositories.Common;

public interface IWriteRepository<TEntity> : IAddRepository<TEntity>, IUpdateRepository<TEntity> where TEntity : class
{
    void Remove(TEntity entity);
    void RemoveRange(IEnumerable<TEntity> entities);
}
