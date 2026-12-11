using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Models.Queries;
public sealed record ReviewQueryParams(PaginationParams Pagination)
{
    public int? Rating {get;init;}
    public ReviewModerationStatus? ModerationStatus {get;init;}
    public bool? HasReply {get;init;}
    public bool IsDeleted {get;init;}
    public string? Keyword {get;init;}
    public int? DoctorId {get;init;}
    public int? PatientId {get;init;}
    public DateOnly? FromDate {get;init;}
    public DateOnly? ToDate {get;init;}
    public string SortBy {get;init;}="CreatedAt";
    public string SortDirection {get;init;}="DESC";
}
