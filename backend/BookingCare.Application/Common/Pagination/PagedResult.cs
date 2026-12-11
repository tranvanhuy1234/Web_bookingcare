namespace BookingCare.Application.Common.Pagination;

public sealed record PagedResult<T>
{
    public IReadOnlyList<T> Items { get; }
    public int PageNumber { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages => (int)((TotalCount + (long)PageSize - 1) / PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;

    public PagedResult(IReadOnlyList<T> items, PaginationParams pagination, int totalCount)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(pagination);
        if (totalCount < 0) throw new ArgumentOutOfRangeException(nameof(totalCount));
        Items = items;
        PageNumber = pagination.PageNumber;
        PageSize = pagination.PageSize;
        TotalCount = totalCount;
    }
}
