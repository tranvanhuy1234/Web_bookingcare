using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
namespace BookingCare.API.Models;

public class ScheduleListQuery
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public bool? IsActive { get; set; }
    public string SortBy { get; set; } = "WorkDate";
    public string SortDirection { get; set; } = "ASC";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public virtual ScheduleQueryParams ToQuery(ScheduleClock clock)
    {
        try { return new(new PaginationParams(PageNumber, PageSize), FromDate ?? clock.Now.Date.AddDays(-30),
            ToDate ?? clock.Now.Date.AddDays(31), IsActive: IsActive, SortBy: SortBy, SortDirection: SortDirection); }
        catch (ArgumentOutOfRangeException) { throw new ValidationException("Phân trang không hợp lệ."); }
    }
}
public sealed class AdminScheduleListQuery : ScheduleListQuery
{
    public string? Keyword { get; set; }
    public int? DoctorId { get; set; }
    public int? SpecialtyId { get; set; }
    public override ScheduleQueryParams ToQuery(ScheduleClock clock) => base.ToQuery(clock) with { Keyword = Keyword?.Trim(), DoctorId = DoctorId, SpecialtyId = SpecialtyId };
}
