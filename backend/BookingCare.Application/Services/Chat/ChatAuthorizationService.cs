using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Services.Users;
namespace BookingCare.Application.Services.Chat;
public sealed class ChatAuthorizationService(IConversationRepository conversations,UserManagementGuard guard):IChatAuthorizationService
{
    public async Task<ChatUserScope> CurrentAsync(CancellationToken ct=default)
    {var user=await guard.CurrentAsync(ct);return await ScopeAsync(user.Id,ct);}
    private async Task<ChatUserScope> ScopeAsync(int id,CancellationToken ct)
    {
        var u=await conversations.GetChatScopeAsync(id,ct)??throw new UnauthorizedException();
        if(!u.Patient&&!u.Doctor)throw new ForbiddenException("Chỉ Patient/Doctor liên quan được sử dụng Chat.","CHAT_ACCESS_DENIED");
        return u;
    }
    public async Task<ChatAppointment> AppointmentAsync(int id,bool write,CancellationToken ct=default)
    {
        ChatRules.Positive(id);var u=await CurrentAsync(ct);
        var a=await conversations.GetChatAppointmentAsync(id,ct)??throw new NotFoundException("Không tìm thấy lịch hẹn.","APPOINTMENT_NOT_FOUND");
        ChatRules.Ownership(a,u);
        if(write&&(!ChatRules.Open(a.Status)||!a.PatientEligible||!a.DoctorEligible))throw new ConflictException("Lịch hẹn hiện không cho phép trò chuyện mới.","APPOINTMENT_CHAT_NOT_ALLOWED");
        return a;
    }
    public async Task<ChatState> ConversationAsync(long id,bool write=false,bool tracking=false,CancellationToken ct=default,int? trustedUserId=null)
    {
        ChatRules.Positive(id);var u=trustedUserId.HasValue?await ScopeAsync(trustedUserId.Value,ct):await CurrentAsync(ct);
        var c=await conversations.GetForChatAsync(id,tracking,ct)??throw ChatRules.MissingConversation();
        var a=c.AppointmentId.HasValue?await conversations.GetChatAppointmentAsync(c.AppointmentId.Value,ct):null;
        if(a is null||c.Type!=BookingCare.Domain.Enums.ConversationType.Appointment)throw ChatRules.MissingConversation();ChatRules.Ownership(a,u);
        if(c.Members.Count!=2||c.Members.Any(m=>m.LeftAt!=null)||!c.Members.Any(m=>m.UserId==a.PatientUserId)||
            !c.Members.Any(m=>m.UserId==a.DoctorUserId)||!c.Members.Any(m=>m.UserId==u.UserId))throw ChatRules.MissingConversation();
        var s=new ChatState(c,a,u);
        if(write&&!s.CanSend)throw new ConflictException("Cuộc trò chuyện hiện chỉ cho phép đọc lịch sử.",c.IsActive?"APPOINTMENT_CHAT_NOT_ALLOWED":"CONVERSATION_NOT_ACTIVE");
        return s;
    }
}
