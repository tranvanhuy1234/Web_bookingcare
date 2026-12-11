using BookingCare.Application.Common.Pagination;
namespace BookingCare.Application.Models.Queries;
public sealed record AuditLogQueryParams
{
    public string? Keyword {get;init;}
    public int? UserId {get;init;}
    public string? Action {get;init;}
    public string? EntityName {get;init;}
    public string? EntityId {get;init;}
    public DateOnly? FromDate {get;init;}
    public DateOnly? ToDate {get;init;}
    public bool? IsSuccess {get;init;}
    public string? CorrelationId {get;init;}
    public string SortDirection {get;init;}="desc";
    public int PageNumber {get;init;}=1;
    public int PageSize {get;init;}=20;
}
