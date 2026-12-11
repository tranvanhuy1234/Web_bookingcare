using System.Linq.Expressions;

namespace BookingCare.Application.Interfaces.Repositories.Common;

public interface IUpdateRepository<TEntity> where TEntity : class
{
    // Entity detached bắt buộc chỉ rõ các scalar property được sửa.
    void Update(TEntity entity, params Expression<Func<TEntity, object?>>[] properties);
    void UpdateRange(IEnumerable<TEntity> entities, params Expression<Func<TEntity, object?>>[] properties);
}
