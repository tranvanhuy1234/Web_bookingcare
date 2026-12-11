using BookingCare.Application.Common.Pagination;
namespace BookingCare.Application.Models.Queries;

public sealed record ScheduleQueryParams(PaginationParams Pagination, DateOnly FromDate, DateOnly ToDate,
    string? Keyword = null, int? DoctorId = null, int? SpecialtyId = null, bool? IsActive = null,
    string SortBy = "WorkDate", string SortDirection = "ASC");
