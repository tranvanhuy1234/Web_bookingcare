using BookingCare.API.Models;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace BookingCare.API.Controllers;
[ApiController,Route("api/chat/conversations/{id:long}"),Authorize(Roles="Patient,Doctor"),EnableRateLimiting("chat"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class MessagesController(IMessageService messages,IChatAuthorizationService auth):ControllerBase
{
    [HttpGet("messages")] public async Task<ActionResult<CursorPagedResult<MessageDto>>> List(long id,[FromQuery]MessageListQuery query,CancellationToken ct)=>Ok(await messages.GetMessagesAsync(id,query.ToQuery(),ct));
    [HttpGet("messages/{messageId:long}")] public async Task<ActionResult<MessageDto>> Detail(long id,long messageId,CancellationToken ct)=>Ok(await messages.GetMessageByIdAsync(id,messageId,ct));
    [HttpPost("messages"),ProducesResponseType<MessageDto>(201),ProducesResponseType<MessageDto>(200)]
    public async Task<ActionResult<MessageDto>> Send(long id,SendMessageRequest request,CancellationToken ct)=>CreatedOrExisting(id,await messages.SendMessageAsync(id,request,ct));
    [EnableRateLimiting("chat-upload")]
    [HttpPost("messages/attachments"),Consumes("multipart/form-data"),RequestSizeLimit(10551296)]
    [RequestFormLimits(MultipartBodyLengthLimit=10551296,MemoryBufferThreshold=11534336,ValueCountLimit=4,ValueLengthLimit=1024,MultipartHeadersCountLimit=8)]
    [ProducesResponseType<MessageDto>(201),ProducesResponseType<MessageDto>(200)]
    public async Task<ActionResult<MessageDto>> Attachment(long id,[FromForm]ChatAttachmentForm request,CancellationToken ct)
    {
        await auth.ConversationAsync(id,ct:ct);
        if(Request.Form.Files.Count!=1)throw new ValidationException("Mỗi tin nhắn chỉ nhận một tệp.","INVALID_ATTACHMENT_TYPE");
        await using var input=request.File.OpenReadStream();
        return CreatedOrExisting(id,await messages.SendAttachmentAsync(id,request.ClientMessageId,request.ReplyToMessageId,
            new(input,request.File.FileName,request.File.ContentType,request.File.Length),ct));
    }
    private ActionResult<MessageDto> CreatedOrExisting(long id,MessageCreatedResult r)=>r.Created?CreatedAtAction(nameof(Detail),new{id,messageId=r.Message.Id},r.Message):Ok(r.Message);
    [HttpPut("messages/{messageId:long}")] public async Task<ActionResult<MessageDto>> Update(long id,long messageId,UpdateMessageRequest request,CancellationToken ct)=>Ok(await messages.UpdateMessageAsync(id,messageId,request,ct));
    [HttpDelete("messages/{messageId:long}"),ProducesResponseType(204)]
    public async Task<IActionResult> Delete(long id,long messageId,[FromHeader(Name="X-Expected-Version")]string expectedVersion,CancellationToken ct)
    {await messages.DeleteMessageAsync(id,messageId,expectedVersion,ct);return NoContent();}
    [HttpPatch("read"),ProducesResponseType(204)]
    public async Task<IActionResult> Read(long id,MarkConversationReadRequest request,CancellationToken ct)
    {await messages.MarkAsReadAsync(id,request.LastReadMessageId,ct);return NoContent();}
    [HttpGet("messages/{messageId:long}/attachment")]
    public async Task<IActionResult> Download(long id,long messageId,CancellationToken ct)
    {
        var file=await messages.GetAttachmentAsync(id,messageId,ct);
        Response.Headers.CacheControl="no-store";Response.Headers["X-Content-Type-Options"]="nosniff";
        return File(file.Content,file.ContentType,file.Name,enableRangeProcessing:false);
    }
}
