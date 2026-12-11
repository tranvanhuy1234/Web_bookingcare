using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Chat;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Chat;
public sealed class ConversationService(IConversationRepository conversations,IChatAuthorizationService auth,ChatWrite write,TimeProvider time):IConversationService
{
    public async Task<ConversationEligibilityDto> GetEligibilityAsync(int appointmentId,CancellationToken ct=default)
    {
        var a=await auth.AppointmentAsync(appointmentId,false,ct);var c=await conversations.GetByAppointmentIdAsync(appointmentId,cancellationToken:ct);
        if(c is not null){var s=await auth.ConversationAsync(c.Id,ct:ct);return new(appointmentId,ChatRules.Id(c.Id),false,true,s.CanSend,!s.CanSend,s.CanSend?null:"APPOINTMENT_CHAT_NOT_ALLOWED");}
        var can=ChatRules.Open(a.Status)&&a.PatientEligible&&a.DoctorEligible;
        return new(appointmentId,null,can,false,false,!can,can?null:"APPOINTMENT_CHAT_NOT_ALLOWED");
    }
    public async Task<ConversationCreatedResult> CreateOrGetAsync(int appointmentId,CancellationToken ct=default)
    {
        await auth.AppointmentAsync(appointmentId,false,ct);
        var result=await write.RunAsync(appointmentId,null,async ()=>{
            var a=await auth.AppointmentAsync(appointmentId,false,ct);
            var old=await conversations.GetByAppointmentIdAsync(appointmentId,cancellationToken:ct);
            if(old is not null){await auth.ConversationAsync(old.Id,ct:ct);return (Conversation:old,Created:false);}
            a=await auth.AppointmentAsync(appointmentId,true,ct);var user=await auth.CurrentAsync(ct);var now=time.GetUtcNow().UtcDateTime;
            var c=new Conversation{Type=ConversationType.Appointment,AppointmentId=appointmentId,CreatedByUserId=user.UserId,CreatedAt=now,IsActive=true};
            c.Members.Add(new(){UserId=a.PatientUserId,Conversation=c,JoinedAt=now});
            c.Members.Add(new(){UserId=a.DoctorUserId,Conversation=c,JoinedAt=now});
            await conversations.AddAsync(c,ct);return (Conversation:c,Created:true);
        },ct);
        if(result.Created)await write.SignalAsync(new("ConversationUpdated",ChatRules.Id(result.Conversation.Id)),ct);
        return new(await GetConversationByIdAsync(result.Conversation.Id,ct),result.Created);
    }
    public async Task<PagedResult<ConversationDto>> GetMyConversationsAsync(ConversationQueryParams q,CancellationToken ct=default)
    {
        if(q.Keyword?.Length>200)throw new ValidationException("Từ khóa tối đa 200 ký tự.","INVALID_CHAT_QUERY");
        var user=await auth.CurrentAsync(ct);var rows=await conversations.SearchChatAsync(user,q with{Keyword=q.Keyword?.Trim()},ct);
        return new(rows.Items.Select(ChatRules.Map).ToList(),q.Pagination,rows.TotalCount);
    }
    public async Task<ConversationDetailDto> GetConversationByIdAsync(long id,CancellationToken ct=default)
    {
        var s=await auth.ConversationAsync(id,ct:ct);
        var card=await conversations.GetChatCardAsync(s.User,id,ct)??throw ChatRules.MissingConversation();
        var a=s.Appointment;
        return new(ChatRules.Map(card),a.Status,a.WorkDate,
            [new(a.PatientUserId,a.PatientName,"Patient",a.PatientAvatar,s.Conversation.Members.Single(m=>m.UserId==a.PatientUserId).LastReadMessageId is {} p?ChatRules.Id(p):null),
             new(a.DoctorUserId,a.DoctorName,"Doctor",a.DoctorAvatar,s.Conversation.Members.Single(m=>m.UserId==a.DoctorUserId).LastReadMessageId is {} d?ChatRules.Id(d):null)],
            s.Me.LastReadMessageId is {} me?ChatRules.Id(me):null,s.Other.LastReadMessageId is {} other?ChatRules.Id(other):null,s.CanSend,!s.CanSend);
    }
    public async Task SetPreferenceAsync(long id,string action,CancellationToken ct=default)
    {
        if(action is not ("archive" or "unarchive" or "mute" or "unmute"))throw new ValidationException("Thao tác không hợp lệ.","INVALID_CHAT_ACTION");
        var hint=await auth.ConversationAsync(id,ct:ct);var changed=false;
        await write.RunAsync(hint.Appointment.Id,id,async ()=>{
            var s=await auth.ConversationAsync(id,tracking:true,ct:ct);
            if(action is "archive" or "unarchive"){var value=action=="archive";changed=s.Me.IsArchived!=value;s.Me.IsArchived=value;}
            else{var value=action=="mute";changed=s.Me.IsMuted!=value;s.Me.IsMuted=value;}
            return true;
        },ct);
        if(changed)await write.SignalAsync(new("ConversationUpdated",ChatRules.Id(id)),ct);
    }
    public async Task<ChatUnreadCountDto> GetUnreadCountAsync(CancellationToken ct=default)=>new(await conversations.CountChatUnreadAsync(await auth.CurrentAsync(ct),ct));
}
