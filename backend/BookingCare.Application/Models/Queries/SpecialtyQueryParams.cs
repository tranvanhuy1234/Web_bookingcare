namespace BookingCare.Application.Models.Queries;

// Public and admin use the same query contract; service validates the appropriate sort whitelist.
public sealed class SpecialtyQueryParams
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public string? SortBy { get; set; }
    public string SortDirection { get; set; } = "ASC";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

