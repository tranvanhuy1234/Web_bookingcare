using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Options;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Chat;
public static class ChatRules
{
    public static string Id(long id)=>id.ToString(CultureInfo.InvariantCulture);
    public static long Parse(string? id,string code="INVALID_CHAT_ID")=>
        long.TryParse(id,NumberStyles.None,CultureInfo.InvariantCulture,out var n)&&n>0?n:throw new ValidationException("Mã tài nguyên không hợp lệ.",code);
    public static long? OptionalId(string? id)=>id is null?null:Parse(id);
    public static void Positive(long id){if(id<=0)throw new ValidationException("Mã tài nguyên không hợp lệ.","INVALID_CHAT_ID");}
    public static void ClientId(Guid id){if(id==Guid.Empty)throw new ValidationException("ClientMessageId phải là GUID khác rỗng.","INVALID_CLIENT_MESSAGE_ID");}
    public static string Text(string? content,ChatOptions options)
    {
        if(string.IsNullOrWhiteSpace(content))throw new ValidationException("Tin nhắn không được rỗng.","MESSAGE_EMPTY");
        if(content.Length>options.MaxMessageLength)throw new ValidationException("Tin nhắn vượt giới hạn ký tự.","MESSAGE_TOO_LONG");
        return content.Trim();
    }
    public static bool Open(AppointmentStatus status)=>status is AppointmentStatus.Pending or AppointmentStatus.Confirmed or AppointmentStatus.Completed;
    public static void Ownership(ChatAppointment a,ChatUserScope u)
    {
        if(!(u.Patient&&a.PatientUserId==u.UserId||u.Doctor&&a.DoctorUserId==u.UserId))throw MissingConversation();
        if(a.PatientUserId==a.DoctorUserId)throw new ConflictException("Lịch hẹn phải có hai người tham gia khác nhau.","INVALID_CHAT_PARTICIPANTS");
    }
    public static NotFoundException MissingConversation()=>new("Không tìm thấy cuộc trò chuyện.","CONVERSATION_NOT_FOUND");
    public static NotFoundException MissingMessage()=>new("Không tìm thấy tin nhắn.","MESSAGE_NOT_FOUND");
    public static string Version(Message m)
    {
        using var bytes=new MemoryStream();using(var w=new BinaryWriter(bytes,Encoding.UTF8,true))
        {
            w.Write(m.Id);w.Write(m.ConversationId);w.Write(m.SenderId);w.Write(m.ClientMessageId.ToByteArray());w.Write((int)m.MessageType);
            foreach(var s in new[]{m.Content,m.AttachmentUrl,m.AttachmentName,m.AttachmentContentType}){w.Write(s is not null);if(s is not null)w.Write(s);}
            w.Write(m.AttachmentSize??-1);w.Write(m.ReplyToMessageId??0);w.Write(m.CreatedAt.Ticks);w.Write(m.EditedAt?.Ticks??0);w.Write(m.IsDeleted);w.Write(m.DeletedAt?.Ticks??0);
        }
        return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
    }
    public static void Expect(Message m,string? token)
    {
        if(token is null||token.Length!=64||!token.All(Uri.IsHexDigit))throw new ValidationException("Phiên bản tin nhắn không hợp lệ.","INVALID_EXPECTED_VERSION");
        if(!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(token),Convert.FromHexString(Version(m))))
            throw new ConflictException("Tin nhắn đã thay đổi. Vui lòng tải lại.","CONCURRENCY_CONFLICT");
    }
    public static bool InWindow(Message m,DateTime now,int minutes)=>now>=m.CreatedAt&&now<=m.CreatedAt.AddMinutes(minutes);
    public static MessageDto Map(MessageRecord row,ChatState state,DateTime now,ChatOptions options)
    {
        var m=row.Message;var own=m.SenderId==state.User.UserId;var live=!m.IsDeleted;var mutable=live&&own&&state.CanSend;
        var attachment=live&&m.MessageType is MessageType.Image or MessageType.File?
            new AttachmentDto(m.AttachmentName!,m.AttachmentSize!.Value,m.AttachmentContentType!,
                $"/chat/conversations/{Id(m.ConversationId)}/messages/{Id(m.Id)}/attachment"):null;
        return new(Id(m.Id),Id(m.ConversationId),m.SenderId,row.SenderName,m.ClientMessageId,m.MessageType,live?m.Content:null,attachment,live?row.Reply:null,
            m.CreatedAt,m.EditedAt,m.IsDeleted,Version(m),mutable&&m.MessageType==MessageType.Text&&InWindow(m,now,options.EditMessageWindowMinutes),
            mutable&&InWindow(m,now,options.DeleteMessageWindowMinutes));
    }
    public static ConversationDto Map(ConversationCard c)=>new(Id(c.Id),c.AppointmentId,c.AppointmentCode,c.ParticipantName,c.ParticipantAvatarUrl,c.ParticipantRole,
        c.Preview,c.LastType,c.LastMessageAt,c.CreatedAt,c.UnreadCount,c.IsMuted,c.IsArchived,!c.CanSend,c.CanSend);
}
