using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Enums;
namespace BookingCare.API.Models;
public class AppointmentPageQuery
{
    public int PageNumber {get;set;}=1;
    public int PageSize {get;set;}=10;
    public PaginationParams Pagination()
    {try{return new(PageNumber,PageSize);}catch(ArgumentOutOfRangeException){throw new ValidationException("Phân trang không hợp lệ.");}}
}
public class AppointmentListQuery : AppointmentPageQuery
{
    public AppointmentStatus? Status {get;set;}
    public DateOnly? FromDate {get;set;}
    public DateOnly? ToDate {get;set;}
    public bool Upcoming {get;set;}
    public bool History {get;set;}
    public string SortBy {get;set;}="AppointmentDate";
    public string SortDirection {get;set;}="DESC";
    public virtual AppointmentQueryParams ToQuery()=>new(Pagination()){Status=Status,FromDate=FromDate,ToDate=ToDate,Upcoming=Upcoming,History=History,SortBy=SortBy,SortDirection=SortDirection};
}
public class DoctorAppointmentListQuery : AppointmentListQuery
{
    public string? Keyword {get;set;}
    public override AppointmentQueryParams ToQuery()=>base.ToQuery() with{Keyword=Keyword?.Trim()};
}
public sealed class AdminAppointmentListQuery : DoctorAppointmentListQuery
{
    public int? DoctorId {get;set;}
    public int? PatientId {get;set;}
    public int? SpecialtyId {get;set;}
    public decimal? MinFee {get;set;}
    public decimal? MaxFee {get;set;}
    public override AppointmentQueryParams ToQuery()=>base.ToQuery() with{DoctorId=DoctorId,PatientId=PatientId,SpecialtyId=SpecialtyId,MinFee=MinFee,MaxFee=MaxFee};
}
