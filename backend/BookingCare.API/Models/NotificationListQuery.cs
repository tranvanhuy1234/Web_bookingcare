using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Enums;
namespace BookingCare.API.Models;
public sealed class NotificationListQuery
{
    public bool? IsRead {get;set;}
    public NotificationType? Type {get;set;}
    public DateOnly? FromDate {get;set;}
    public DateOnly? ToDate {get;set;}
    public int PageNumber {get;set;}=1;
    public int PageSize {get;set;}=20;
    public NotificationQueryParams ToQuery()
    {try{return new(new PaginationParams(PageNumber,PageSize),IsRead,Type,FromDate,ToDate);}catch(ArgumentOutOfRangeException){throw new ValidationException("Phân trang không hợp lệ.","INVALID_PAGINATION");}}
}
