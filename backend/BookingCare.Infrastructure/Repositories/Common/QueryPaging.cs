using System.Linq.Expressions;
using BookingCare.Application.Common.Pagination;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories.Common;

internal static class QueryPaging
{
    public static async Task<PagedResult<TResult>> PageAsync<TEntity, TResult>(
        IOrderedQueryable<TEntity> query, Expression<Func<TEntity, TResult>> projection,
        PaginationParams pagination, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(pagination.Skip).Take(pagination.PageSize)
            .Select(projection).ToListAsync(cancellationToken);
        return new PagedResult<TResult>(items, pagination, totalCount);
    }

    public static async Task<PagedResult<T>> PageAsync<T>(IOrderedQueryable<T> query, PaginationParams pagination, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pagination);
        // Hai query riêng; không hứa snapshot nhất quán nếu caller không có isolation phù hợp.
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(pagination.Skip).Take(pagination.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, pagination, totalCount);
    }

    public static int Limit(int limit)
    {
        if (limit is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(limit));
        return limit;
    }

    public static DateTime Utc(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("Cần thời điểm UTC.", nameof(utc));
        return utc;
    }

    public static void DateRange(DateOnly from, DateOnly to)
    {
        if (to < from) throw new ArgumentException("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
    }

    public static void UtcRange(DateTime? from, DateTime? to)
    {
        if (from.HasValue) Utc(from.Value);
        if (to.HasValue) Utc(to.Value);
        if (from.HasValue && to.HasValue && to.Value < from.Value)
            throw new ArgumentException("Khoảng thời gian không hợp lệ.");
    }
}
