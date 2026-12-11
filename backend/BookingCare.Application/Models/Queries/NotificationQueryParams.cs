using BookingCare.Application.Common.Pagination;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Models.Queries;
public sealed record NotificationQueryParams(PaginationParams Pagination,bool? IsRead=null,NotificationType? Type=null,DateOnly? FromDate=null,DateOnly? ToDate=null);
