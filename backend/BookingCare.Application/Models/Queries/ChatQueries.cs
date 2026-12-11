using BookingCare.Application.Common.Pagination;
namespace BookingCare.Application.Models.Queries;
public sealed record ConversationQueryParams(PaginationParams Pagination,string? Keyword=null,bool IsArchived=false,bool? HasUnread=null);
public sealed record MessageQueryParams(long? BeforeId=null,long? AfterId=null,int? PageSize=null);
