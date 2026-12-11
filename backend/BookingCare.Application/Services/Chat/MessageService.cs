using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Options;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using Microsoft.Extensions.Logging;
namespace BookingCare.Application.Services.Chat;
public sealed class MessageService(IMessageRepository messages,IChatAuthorizationService auth,ChatWrite write,IUnitOfWork work,
    IChatAttachmentValidator validator,IChatFileStorageService files,IChatNotificationHandler notifications,ChatOptions options,TimeProvider time,ILogger<MessageService> logger):IMessageService
{
    private DateTime Now=>time.GetUtcNow().UtcDateTime;
    private static ConflictException Duplicate()=>new("ClientMessageId đã được dùng cho tin nhắn khác.","CLIENT_MESSAGE_ID_CONFLICT");
    private async Task<Message?> RetryAsync(ChatState state,Guid clientId,MessageType type,string? content,long? reply,ValidatedChatFile? file,CancellationToken ct)
    {
        var old=await messages.GetByClientMessageIdAsync(state.User.UserId,clientId,cancellationToken:ct);
        if(old is null)return null;
        if(old.ConversationId!=state.Conversation.Id||old.MessageType!=type||old.ReplyToMessageId!=reply)throw Duplicate();
        if(old.IsDeleted||old.EditedAt.HasValue)return old; // Original payload is unavailable; never recreate or restore.
        if(type==MessageType.Text&&old.Content!=content)throw Duplicate();
        if(type!=MessageType.Text&&(file is null||old.AttachmentUrl is null||!old.AttachmentUrl.Contains("_"+file.Hash+".",StringComparison.Ordinal)||
            old.AttachmentName!=file.Name||old.AttachmentContentType!=file.ContentType||old.AttachmentSize!=file.Content.LongLength))throw Duplicate();
        return old;
    }
    private async Task ReplyAsync(long conversationId,long? reply,CancellationToken ct)
    {
        if(!reply.HasValue)return;
        var target=await messages.GetChatMessageAsync(conversationId,reply.Value,ct:ct);
        if(target is null||target.IsDeleted)throw new ValidationException("Tin nhắn trả lời phải còn tồn tại trong cùng cuộc trò chuyện.","INVALID_REPLY_MESSAGE");
    }
    private async Task<(Message Message,bool Created)> InsertAsync(long id,Guid clientId,MessageType type,string? content,long? reply,StoredChatFile? file,ValidatedChatFile? validated,CancellationToken ct)
    {
        var hint=await auth.ConversationAsync(id,ct:ct);
        return await write.RunAsync(hint.Appointment.Id,id,async ()=>{
            var state=await auth.ConversationAsync(id,tracking:true,ct:ct);
            var old=await RetryAsync(state,clientId,type,content,reply,validated,ct);
            if(old is not null)return (old,false);
            state=await auth.ConversationAsync(id,true,true,ct);
            await ReplyAsync(id,reply,ct);
            var message=new Message{ConversationId=id,SenderId=state.User.UserId,ClientMessageId=clientId,MessageType=type,Content=content,
                ReplyToMessageId=reply,CreatedAt=Now,AttachmentUrl=file?.Reference,AttachmentName=file?.Name,AttachmentSize=file?.Size,AttachmentContentType=file?.ContentType};
            state.Other.IsArchived=false;await messages.AddAsync(message,ct);
            await work.SaveChangesAsync(ct); // ID + persisted CreatedAt, still inside the same transaction.
            state.Conversation.LastMessageAt=state.Conversation.LastMessageAt>message.CreatedAt?state.Conversation.LastMessageAt:message.CreatedAt;
            if(!state.Other.IsMuted)await notifications.HandleAsync(new(id,message.Id,state.Appointment.Id,state.Other.UserId),ct);
            return (message,true);
        },ct);
    }
    private async Task SignalsAsync(long id,long? messageId,string name,CancellationToken ct,int? user=null,string? cursor=null)
    {
        var cid=ChatRules.Id(id);
        await write.SignalAsync(new(name,cid,messageId.HasValue?ChatRules.Id(messageId.Value):null,user,cursor),ct);
        await write.SignalAsync(new("ConversationUpdated",cid),ct);
        if(name!="MessageUpdated")await write.SignalAsync(new("UnreadCountChanged",cid),ct);
    }
    public async Task<MessageCreatedResult> SendMessageAsync(long id,SendMessageRequest request,CancellationToken ct=default)
    {
        ChatRules.ClientId(request.ClientMessageId);var content=ChatRules.Text(request.Content,options);var reply=ChatRules.OptionalId(request.ReplyToMessageId);
        var result=await InsertAsync(id,request.ClientMessageId,MessageType.Text,content,reply,null,null,ct);
        if(result.Created)await SignalsAsync(id,result.Message.Id,"MessageReceived",ct);
        return new(await GetMessageByIdAsync(id,result.Message.Id,ct),result.Created);
    }
    public async Task<MessageCreatedResult> SendAttachmentAsync(long id,Guid clientMessageId,string? replyToId,ChatUpload upload,CancellationToken ct=default)
    {
        ChatRules.ClientId(clientMessageId);var reply=ChatRules.OptionalId(replyToId);var state=await auth.ConversationAsync(id,ct:ct);
        var old=await messages.GetByClientMessageIdAsync(state.User.UserId,clientMessageId,cancellationToken:ct);
        if(old is not null&&(old.ConversationId!=id||old.MessageType is not (MessageType.Image or MessageType.File)||old.ReplyToMessageId!=reply))throw Duplicate();
        if(old is {IsDeleted:true})return new(await GetMessageByIdAsync(id,old.Id,ct),false);
        if(!options.EnableAttachmentUpload)throw new FileUploadException(415,"Tính năng đính kèm đang tắt.","INVALID_ATTACHMENT_TYPE");
        if(old is null)await auth.ConversationAsync(id,true,ct:ct);
        var valid=await validator.ValidateAsync(upload,ct);
        if(old is not null)
        {await RetryAsync(state,clientMessageId,valid.Type,null,reply,valid,ct);return new(await GetMessageByIdAsync(id,old.Id,ct),false);}
        var stored=await files.SaveAsync(id,valid,ct);
        (Message Message,bool Created) result;
        try{result=await InsertAsync(id,clientMessageId,valid.Type,null,reply,stored,valid,ct);}
        catch
        {
            if(work.RollbackConfirmed)await CompensateAsync(stored.Reference);
            else logger.LogWarning("Chat attachment outcome uncertain; retain unconfirmed file for administrative review.");
            throw;
        }
        if(!result.Created)await CompensateAsync(stored.Reference); // New random file is unused; existing message references a different file.
        if(result.Created)await SignalsAsync(id,result.Message.Id,"MessageReceived",ct);
        return new(await GetMessageByIdAsync(id,result.Message.Id,ct),result.Created);
    }
    private async Task CompensateAsync(string reference)
    {
        try{await files.DeleteAsync(reference,CancellationToken.None);}
        catch(Exception e){logger.LogWarning("Chat file compensation failed ({FailureType}).",e.GetType().Name);}
    }
    public async Task<CursorPagedResult<MessageDto>> GetMessagesAsync(long id,MessageQueryParams query,CancellationToken ct=default)
    {
        var state=await auth.ConversationAsync(id,ct:ct);var size=query.PageSize??options.DefaultMessagePageSize;
        if(size<1||size>options.MaxMessagePageSize||query.BeforeId<=0||query.AfterId<=0||query.BeforeId.HasValue&&query.AfterId.HasValue)
            throw new ValidationException("Phân trang tin nhắn không hợp lệ.","INVALID_MESSAGE_CURSOR");
        var cursor=query.BeforeId??query.AfterId;
        if(cursor.HasValue&&await messages.GetChatMessageAsync(id,cursor.Value,ct:ct) is null)throw new ValidationException("Mốc tin nhắn không thuộc cuộc trò chuyện.","INVALID_MESSAGE_CURSOR");
        var page=await messages.GetChatPageAsync(id,query.BeforeId,query.AfterId,size,ct);
        return new(page.Items.Select(m=>ChatRules.Map(m,state,Now,options)).ToList(),page.NextCursor,page.HasMore);
    }
    public async Task<MessageDto> GetMessageByIdAsync(long id,long messageId,CancellationToken ct=default)
    {
        ChatRules.Positive(messageId);var state=await auth.ConversationAsync(id,ct:ct);
        var row=await messages.GetChatRecordAsync(id,messageId,ct)??throw ChatRules.MissingMessage();
        return ChatRules.Map(row,state,Now,options);
    }
    private async Task ChangeAsync(long id,long messageId,string version,string? content,bool delete,CancellationToken ct)
    {
        ChatRules.Positive(messageId);var hint=await auth.ConversationAsync(id,ct:ct);var changed=false;
        await write.RunAsync(hint.Appointment.Id,id,async ()=>{
            var state=await auth.ConversationAsync(id,true,true,ct);
            var message=await messages.GetChatMessageAsync(id,messageId,true,ct)??throw ChatRules.MissingMessage();
            if(message.SenderId!=state.User.UserId)throw ChatRules.MissingMessage();
            ChatRules.Expect(message,version);
            if(message.IsDeleted)throw new ConflictException("Tin nhắn đã thu hồi.","MESSAGE_ALREADY_DELETED");
            if(!ChatRules.InWindow(message,Now,delete?options.DeleteMessageWindowMinutes:options.EditMessageWindowMinutes))
                throw new ConflictException("Đã hết thời hạn thay đổi tin nhắn.",delete?"MESSAGE_DELETE_EXPIRED":"MESSAGE_EDIT_EXPIRED");
            if(delete){message.IsDeleted=true;message.DeletedAt=Now;changed=true;}
            else
            {
                if(message.MessageType!=MessageType.Text)throw new ValidationException("Chỉ chỉnh sửa tin nhắn văn bản.","INVALID_MESSAGE_TYPE");
                var text=ChatRules.Text(content,options);
                if(text!=message.Content){message.Content=text;var previous=message.EditedAt??message.CreatedAt;message.EditedAt=Now>previous?Now:previous.AddTicks(1);changed=true;}
            }
            return true;
        },ct);
        if(changed)await SignalsAsync(id,messageId,delete?"MessageDeleted":"MessageUpdated",ct);
    }
    public async Task<MessageDto> UpdateMessageAsync(long id,long messageId,UpdateMessageRequest request,CancellationToken ct=default)
    {await ChangeAsync(id,messageId,request.ExpectedVersion,request.Content,false,ct);return await GetMessageByIdAsync(id,messageId,ct);}
    public Task DeleteMessageAsync(long id,long messageId,string expectedVersion,CancellationToken ct=default)=>ChangeAsync(id,messageId,expectedVersion,null,true,ct);
    public async Task MarkAsReadAsync(long id,string lastReadMessageId,CancellationToken ct=default)
    {
        var cursor=ChatRules.Parse(lastReadMessageId,"INVALID_READ_CURSOR");var hint=await auth.ConversationAsync(id,ct:ct);var changed=false;
        await write.RunAsync(hint.Appointment.Id,id,async ()=>{
            var state=await auth.ConversationAsync(id,tracking:true,ct:ct);
            if(await messages.GetChatMessageAsync(id,cursor,ct:ct) is null)throw new ValidationException("Mốc đọc không thuộc cuộc trò chuyện.","INVALID_READ_CURSOR");
            if(cursor>(state.Me.LastReadMessageId??0)){state.Me.LastReadMessageId=cursor;changed=true;}
            return true;
        },ct);
        if(changed)await SignalsAsync(id,null,"MessageRead",ct,hint.User.UserId,lastReadMessageId);
    }
    public async Task<ChatDownload> GetAttachmentAsync(long id,long messageId,CancellationToken ct=default)
    {
        await auth.ConversationAsync(id,ct:ct);
        var message=await messages.GetChatMessageAsync(id,messageId,ct:ct);
        if(message is null||message.IsDeleted||message.MessageType is not (MessageType.Image or MessageType.File)||message.AttachmentUrl is null)
            throw new NotFoundException("Không tìm thấy tệp đính kèm.","ATTACHMENT_NOT_FOUND");
        return new(await files.OpenReadAsync(message.AttachmentUrl,ct),message.AttachmentName!,message.AttachmentContentType!,message.MessageType==MessageType.Image);
    }
}
