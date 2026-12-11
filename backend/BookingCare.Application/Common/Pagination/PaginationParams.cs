namespace BookingCare.Application.Common.Pagination;

/// <summary>Tham số không hợp lệ bị từ chối, không tự clamp hoặc phân trang không giới hạn.</summary>
public sealed record PaginationParams
{
    public int PageNumber { get; }
    public int PageSize { get; }
    public int Skip { get; }

    public PaginationParams(int pageNumber = 1, int pageSize = 10)
    {
        if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
        if (pageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(pageSize));
        var skip = (long)(pageNumber - 1) * pageSize;
        if (skip > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(pageNumber), "Offset vượt giới hạn.");
        PageNumber = pageNumber;
        PageSize = pageSize;
        Skip = (int)skip;
    }
}
