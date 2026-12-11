using BookingCare.Application.Common.Pagination;

namespace BookingCare.Tests.UnitTests.Pagination;

public sealed class PaginationTests
{
    [Fact]
    public void DefaultsArePageOneAndTenItems()
    {
        var page = new PaginationParams();
        Assert.Equal(1, page.PageNumber);
        Assert.Equal(10, page.PageSize);
        Assert.Equal(0, page.Skip);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public void InvalidParametersAndOffsetOverflowAreRejected(int number, int size) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PaginationParams(number, size));

    [Theory]
    [InlineData(0, 1, 0, false, false)]
    [InlineData(21, 2, 3, true, true)]
    [InlineData(21, 3, 3, true, false)]
    [InlineData(21, 9, 3, true, false)]
    [InlineData(int.MaxValue, 1, 214748365, false, true)]
    public void ResultMetadataIsCorrect(int total, int page, int pages, bool previous, bool next)
    {
        var result = new PagedResult<int>([], new PaginationParams(page), total);
        Assert.Equal(pages, result.TotalPages);
        Assert.Equal(previous, result.HasPreviousPage);
        Assert.Equal(next, result.HasNextPage);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void PageSizeOneHundredIsValid() => Assert.Equal(100, new PaginationParams(1, 100).PageSize);
}
