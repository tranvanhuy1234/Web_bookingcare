using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Enums;
namespace BookingCare.API.Models;
public sealed class ReviewListQuery
{
    public int? Rating {get;set;}
    public ReviewModerationStatus? ModerationStatus {get;set;}
    public bool? HasReply {get;set;}
    public bool IsDeleted {get;set;}
    public string? Keyword {get;set;}
    public int? DoctorId {get;set;}
    public int? PatientId {get;set;}
    public DateOnly? FromDate {get;set;}
    public DateOnly? ToDate {get;set;}
    public string SortBy {get;set;}="CreatedAt";
    public string SortDirection {get;set;}="DESC";
    public int PageNumber {get;set;}=1;
    public int PageSize {get;set;}=10;
    public ReviewQueryParams ToQuery()=>new(ProfileQueryPaging.Page(PageNumber,PageSize))
    {Rating=Rating,ModerationStatus=ModerationStatus,HasReply=HasReply,IsDeleted=IsDeleted,Keyword=Keyword,DoctorId=DoctorId,PatientId=PatientId,
     FromDate=FromDate,ToDate=ToDate,SortBy=SortBy,SortDirection=SortDirection};
}
