using BookingCare.Application.Models.Queries;
using Microsoft.AspNetCore.Http;
namespace BookingCare.API.Models;
public sealed class ConversationListQuery
{
    public string? Keyword {get;set;}
    public bool IsArchived {get;set;}
    public bool? HasUnread {get;set;}
    public int PageNumber {get;set;}=1;
    public int PageSize {get;set;}=20;
    public ConversationQueryParams ToQuery()=>new(ProfileQueryPaging.Page(PageNumber,PageSize),Keyword,IsArchived,HasUnread);
}
public sealed class MessageListQuery
{
    public long? BeforeId {get;set;}
    public long? AfterId {get;set;}
    public int? PageSize {get;set;}
    public MessageQueryParams ToQuery()=>new(BeforeId,AfterId,PageSize);
}
public sealed class ChatAttachmentForm
{
    public Guid ClientMessageId {get;set;}
    public string? ReplyToMessageId {get;set;}
    public IFormFile File {get;set;}=null!;
}
