using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Enums;
namespace BookingCare.API.Models;
public sealed class DoctorListQuery
{
    public string? Keyword {get;set;}
    public int? SpecialtyId {get;set;}
    public decimal? MinFee {get;set;}
    public decimal? MaxFee {get;set;}
    public int? MinExperience {get;set;}
    public int? MaxExperience {get;set;}
    public bool? IsActive {get;set;}
    public bool IsDeleted {get;set;}
    public string SortBy {get;set;}="Name";
    public string SortDirection {get;set;}="ASC";
    public int PageNumber {get;set;}=1;
    public int PageSize {get;set;}=10;
    public DoctorQuery ToQuery()=>new(ProfileQueryPaging.Page(PageNumber,PageSize),Keyword?.Trim(),SpecialtyId,MinFee,MaxFee,MinExperience,IsActive)
    { MaxExperienceYears=MaxExperience,IsDeleted=IsDeleted,SortBy=SortBy,SortDirection=SortDirection };
}
public sealed class PatientListQuery
{
    public string? Keyword {get;set;}
    public Gender? Gender {get;set;}
    public int? MinAge {get;set;}
    public int? MaxAge {get;set;}
    public bool? IsActive {get;set;}
    public string SortBy {get;set;}="Name";
    public string SortDirection {get;set;}="ASC";
    public int PageNumber {get;set;}=1;
    public int PageSize {get;set;}=10;
    public PatientQuery ToQuery()=>new(ProfileQueryPaging.Page(PageNumber,PageSize),Keyword?.Trim(),IsActive)
    { Gender=Gender,MinAge=MinAge,MaxAge=MaxAge,SortBy=SortBy,SortDirection=SortDirection };
}
internal static class ProfileQueryPaging
{
    public static PaginationParams Page(int number,int size)
    {
        if(number<1 || size is <1 or >100 || (long)(number-1)*size>int.MaxValue)throw new ValidationException("Phân trang không hợp lệ.");
        return new(number,size);
    }
}

