using BookingCare.Application.Common.Pagination;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.DTOs.Chat;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
using BookingCare.Infrastructure.Data;
using BookingCare.Infrastructure.Repositories.Common;
using Microsoft.EntityFrameworkCore;

namespace BookingCare.Infrastructure.Repositories;

public sealed class ConversationRepository(AppDbContext context) : EntityRepository<Conversation, long>(context), IConversationRepository
{
    public Task LockAsync(long id,CancellationToken ct=default)
    {
        if(Context.Database.CurrentTransaction is null)throw new InvalidOperationException("Transaction required.");
        var resource=$"BookingCare:Conversation:{id}";
        return Context.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
            IF @result<0 THROW 51000,'Conversation lock unavailable',1;
            """,ct);
    }
    public Task<ChatUserScope?> GetChatScopeAsync(int id,CancellationToken ct=default)=>Context.Users.AsNoTracking()
        .Where(u=>u.Id==id&&u.IsActive&&!u.IsDeleted&&(u.LockoutEnd==null||u.LockoutEnd<=DateTime.UtcNow))
        .Select(u=>new ChatUserScope(u.Id,u.Patient!=null&&u.UserRoles.Any(r=>r.Role.Name=="Patient"),u.Doctor!=null&&u.UserRoles.Any(r=>r.Role.Name=="Doctor"),
            u.Patient!=null&&u.Patient.IsActive&&u.UserRoles.Any(r=>r.Role.Name=="Patient")||
            u.Doctor!=null&&u.Doctor.IsActive&&!u.Doctor.IsDeleted&&u.UserRoles.Any(r=>r.Role.Name=="Doctor"))).SingleOrDefaultAsync(ct);
    public Task<ChatAppointment?> GetChatAppointmentAsync(int id,CancellationToken ct=default)=>Context.Appointments.AsNoTracking().Where(a=>a.Id==id)
        .Select(a=>new ChatAppointment(a.Id,a.Status,a.PatientId,a.Patient.UserId,a.Patient.User.FullName,a.Patient.User.AvatarUrl,
            a.Patient.IsActive&&a.Patient.User.IsActive&&!a.Patient.User.IsDeleted&&(a.Patient.User.LockoutEnd==null||a.Patient.User.LockoutEnd<=DateTime.UtcNow)&&a.Patient.User.UserRoles.Any(r=>r.Role.Name=="Patient"),
            a.DoctorId,a.Doctor.UserId,a.Doctor.User.FullName,a.Doctor.User.AvatarUrl,
            a.Doctor.IsActive&&!a.Doctor.IsDeleted&&a.Doctor.User.IsActive&&!a.Doctor.User.IsDeleted&&(a.Doctor.User.LockoutEnd==null||a.Doctor.User.LockoutEnd<=DateTime.UtcNow)&&a.Doctor.User.UserRoles.Any(r=>r.Role.Name=="Doctor"),
            a.AppointmentCode,a.TimeSlot.DoctorSchedule.WorkDate)).SingleOrDefaultAsync(ct);
    public Task<Conversation?> GetForChatAsync(long id,bool tracking=false,CancellationToken ct=default)=>
        (tracking?Context.Conversations.AsTracking():Context.Conversations.AsNoTracking()).Include(c=>c.Members)
            .SingleOrDefaultAsync(c=>c.Id==id&&c.Type==ConversationType.Appointment,ct);
    private IQueryable<Conversation> Owned(ChatUserScope u)=>Context.Conversations.AsNoTracking()
        .Where(c=>c.Type==ConversationType.Appointment&&c.AppointmentId!=null&&
            ((u.Patient&&c.Appointment!.Patient.UserId==u.UserId)||(u.Doctor&&c.Appointment!.Doctor.UserId==u.UserId))&&
            c.Appointment!.Patient.UserId!=c.Appointment.Doctor.UserId&&c.Members.Count==2&&
            c.Members.All(m=>m.LeftAt==null&&(m.UserId==c.Appointment.Patient.UserId||m.UserId==c.Appointment.Doctor.UserId))&&
            c.Members.Any(m=>m.UserId==u.UserId));
    private static System.Linq.Expressions.Expression<Func<Conversation,ConversationCard>> Card(int userId)=>
        c=>new ConversationCard {
            Id=c.Id,
            AppointmentId=c.AppointmentId!.Value,
            AppointmentCode=c.Appointment!.AppointmentCode,
            ParticipantName=userId==c.Appointment.Patient.UserId?c.Appointment.Doctor.User.FullName:c.Appointment.Patient.User.FullName,
            ParticipantAvatarUrl=userId==c.Appointment.Patient.UserId?c.Appointment.Doctor.User.AvatarUrl:c.Appointment.Patient.User.AvatarUrl,
            ParticipantRole=userId==c.Appointment.Patient.UserId?"Doctor":"Patient",
            Preview=c.Messages.OrderByDescending(m=>m.Id).Select(m=>m.IsDeleted?"Tin nhắn đã được thu hồi":m.MessageType==MessageType.Text?(m.Content!.Length>100?m.Content.Substring(0,100):m.Content):m.MessageType==MessageType.Image?"Hình ảnh":"Tài liệu").FirstOrDefault(),
            LastType=c.Messages.OrderByDescending(m=>m.Id).Select(m=>(MessageType?)m.MessageType).FirstOrDefault(),
            LastMessageAt=c.LastMessageAt,
            CreatedAt=c.CreatedAt,
            UnreadCount=c.Messages.Count(m=>!m.IsDeleted&&m.SenderId!=userId&&m.Id>(c.Members.Where(x=>x.UserId==userId).Select(x=>x.LastReadMessageId).FirstOrDefault()??0)),
            IsMuted=c.Members.Where(m=>m.UserId==userId).Select(m=>m.IsMuted).FirstOrDefault(),
            IsArchived=c.Members.Where(m=>m.UserId==userId).Select(m=>m.IsArchived).FirstOrDefault(),
            CanSend=c.IsActive&&(c.Appointment.Status==AppointmentStatus.Pending||c.Appointment.Status==AppointmentStatus.Confirmed||c.Appointment.Status==AppointmentStatus.Completed)&&
            c.Appointment.Patient.IsActive&&c.Appointment.Patient.User.IsActive&&!c.Appointment.Patient.User.IsDeleted&&
            c.Appointment.Patient.User.UserRoles.Any(r=>r.Role.Name=="Patient")&&(c.Appointment.Patient.User.LockoutEnd==null||c.Appointment.Patient.User.LockoutEnd<=DateTime.UtcNow)&&
            c.Appointment.Doctor.IsActive&&!c.Appointment.Doctor.IsDeleted&&c.Appointment.Doctor.User.IsActive&&!c.Appointment.Doctor.User.IsDeleted&&
            c.Appointment.Doctor.User.UserRoles.Any(r=>r.Role.Name=="Doctor")&&(c.Appointment.Doctor.User.LockoutEnd==null||c.Appointment.Doctor.User.LockoutEnd<=DateTime.UtcNow)
        };
    public Task<ConversationCard?> GetChatCardAsync(ChatUserScope user,long id,CancellationToken ct=default)=>Owned(user).Where(c=>c.Id==id).Select(Card(user.UserId)).SingleOrDefaultAsync(ct);
    public async Task<PagedResult<ConversationCard>> SearchChatAsync(ChatUserScope user,ConversationQueryParams q,CancellationToken ct=default)
    {
        var source=Owned(user).Select(Card(user.UserId)).Where(c=>c.IsArchived==q.IsArchived);
        if(q.HasUnread.HasValue)source=source.Where(c=>(c.UnreadCount>0)==q.HasUnread.Value);
        if(!string.IsNullOrWhiteSpace(q.Keyword))source=source.Where(c=>c.ParticipantName.Contains(q.Keyword)||c.AppointmentCode.Contains(q.Keyword));
        return await QueryPaging.PageAsync(source.OrderByDescending(c=>c.LastMessageAt??c.CreatedAt).ThenByDescending(c=>c.Id),q.Pagination,ct);
    }
    public Task<int> CountChatUnreadAsync(ChatUserScope user,CancellationToken ct=default)=>Owned(user)
        .SelectMany(c=>c.Messages.Where(m=>!m.IsDeleted&&m.SenderId!=user.UserId&&m.Id>(c.Members.Where(x=>x.UserId==user.UserId).Select(x=>x.LastReadMessageId).FirstOrDefault()??0))).CountAsync(ct);
    public async Task<IReadOnlyList<long>> RelatedChatIdsAsync(ChatUserScope user,int limit,CancellationToken ct=default)=>
        await Owned(user).OrderByDescending(c=>c.LastMessageAt??c.CreatedAt).Select(c=>c.Id).Take(QueryPaging.Limit(limit)).ToListAsync(ct);

    public Task<Conversation?> GetByAppointmentIdAsync(int appointmentId, bool tracking = false, CancellationToken cancellationToken = default) =>
        Query(tracking).SingleOrDefaultAsync(x => x.AppointmentId == appointmentId && x.Type == ConversationType.Appointment, cancellationToken);

    public Task<PagedResult<Conversation>> GetByUserIdAsync(int userId, PaginationParams pagination, bool activeMembersOnly = true, bool? isArchived = false, CancellationToken cancellationToken = default) =>
        QueryPaging.PageAsync(Query().Where(x => (!activeMembersOnly || x.IsActive) && x.Members.Any(m => m.UserId == userId &&
            (!activeMembersOnly || m.LeftAt == null) && (!isArchived.HasValue || m.IsArchived == isArchived.Value)))
            .OrderByDescending(x => x.LastMessageAt ?? x.CreatedAt).ThenByDescending(x => x.Id), pagination, cancellationToken);

    public Task<bool> IsMemberAsync(long conversationId, int userId, bool activeOnly = true, CancellationToken cancellationToken = default) =>
        Context.ConversationMembers.AnyAsync(x => x.ConversationId == conversationId && x.UserId == userId && (!activeOnly || x.LeftAt == null), cancellationToken);

    public async Task<IReadOnlyList<ConversationMemberSummary>> GetMembersAsync(long conversationId, bool activeOnly = true, CancellationToken cancellationToken = default) =>
        await Context.ConversationMembers.AsNoTracking().Where(x => x.ConversationId == conversationId && (!activeOnly || x.LeftAt == null))
            .OrderBy(x => x.JoinedAt).ThenBy(x => x.UserId)
            .Select(x => new ConversationMemberSummary(x.UserId, x.User.FullName, x.JoinedAt, x.LeftAt, x.LastReadMessageId, x.IsMuted, x.IsArchived))
            .ToListAsync(cancellationToken);

    public async Task AddMemberAsync(ConversationMember member, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Context.ConversationMembers.AddAsync(member, cancellationToken);
    }
}
