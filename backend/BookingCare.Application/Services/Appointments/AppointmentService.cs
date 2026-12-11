using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Appointments;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Common;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Mappings;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Options;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Appointments;
public sealed class AppointmentService(IAppointmentRepository appointments,IAppointmentStatusHistoryRepository histories,
    ITimeSlotRepository slots,IDoctorScheduleRepository schedules,AppointmentAccess access,AppointmentBookingValidator validator,
    IAppointmentCodeGenerator codes,IAppointmentStatusTransitionPolicy policy,ScheduleClock clock,TimeProvider time,AppointmentOptions options,
    BookingCare.Application.Interfaces.Persistence.IUnitOfWork work,
    BookingCare.Application.Interfaces.Notifications.IAppointmentNotificationHandler notificationHandler) : IAppointmentService
{
    public async Task<AppointmentDto> CreateAsync(CreateAppointmentRequest r,CancellationToken ct=default)
    {
        if(r.DoctorId<1||r.SpecialtyId<1||r.TimeSlotId<1)throw new ValidationException("Chọn bác sĩ, chuyên khoa và khung giờ hợp lệ.");
        AppointmentRules.Fee(r.ExpectedConsultationFee);var reason=AppointmentRules.Reason(r.Reason);
        var patientId=(await access.ScopeAsync(AppointmentActor.Patient,ct))!.Value;
        var initial=await SlotAsync(r.TimeSlotId,ct);
        var a=await access.MutateAsync(AppointmentActor.Patient,patientId,r.DoctorId,r.SpecialtyId,null,[initial.DoctorScheduleId],async()=>{
            var valid=await validator.ValidateAsync(patientId,r.DoctorId,r.SpecialtyId,r.TimeSlotId,r.ExpectedConsultationFee,null,ct);
            var created=await NewAsync(patientId,r.DoctorId,r.SpecialtyId,valid.Slot,valid.Doctor.ConsultationFee,reason,null,ct);
            await TouchAsync([valid.Slot.DoctorScheduleId],ct);
            await NotifyAsync(BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.Created,AppointmentActor.Patient,null,()=>created.Id,ct);return created;
        },ct);
        return await DetailAsync(AppointmentActor.Patient,a.Id,ct);
    }
    public async Task<PagedResult<AppointmentDto>> ListAsync(AppointmentActor actor,AppointmentQueryParams q,CancellationToken ct=default)
    {
        if(q.Status.HasValue&&!Enum.IsDefined(q.Status.Value)||q.FromDate>q.ToDate||q.Upcoming&&q.History||q.Keyword?.Length>200||
            q.DoctorId is <=0||q.PatientId is <=0||q.SpecialtyId is <=0||q.MinFee<0||q.MaxFee<0||q.MinFee>q.MaxFee||
            q.SortBy is not ("AppointmentDate" or "CreatedAt" or "ConsultationFee")||q.SortDirection is not ("ASC" or "DESC"))
            throw new ValidationException("Bộ lọc lịch hẹn không hợp lệ.");
        if(q.MinFee.HasValue)AppointmentRules.Fee(q.MinFee.Value);
        if(q.MaxFee.HasValue)AppointmentRules.Fee(q.MaxFee.Value);
        var scope=await access.ScopeAsync(actor,ct);
        if(actor==AppointmentActor.Patient)q=q with{PatientId=scope,DoctorId=null,SpecialtyId=null,Keyword=null,MinFee=null,MaxFee=null};
        if(actor==AppointmentActor.Doctor)q=q with{DoctorId=scope,PatientId=null,SpecialtyId=null,MinFee=null,MaxFee=null};
        var now=clock.Now;var result=await appointments.SearchManagementAsync(q,actor!=AppointmentActor.Patient,now.Date,now.Time,ct);
        return new(result.Items.Select(a=>Map(a,actor)).ToArray(),q.Pagination,result.TotalCount);
    }
    public async Task<AppointmentDto> DetailAsync(AppointmentActor actor,int id,CancellationToken ct=default)
    {
        await access.OwnedAsync(actor,id,false,ct);
        return Map(await appointments.GetSnapshotAsync(id,actor!=AppointmentActor.Patient,ct)??throw AppointmentAccess.Missing(),actor);
    }
    public async Task<PagedResult<AppointmentHistoryDto>> HistoryAsync(AppointmentActor actor,int id,PaginationParams pagination,CancellationToken ct=default)
    { await access.OwnedAsync(actor,id,false,ct);return await histories.GetTimelineAsync(id,pagination,ct); }
    public async Task<AppointmentDto> TransitionAsync(AppointmentActor actor,int id,string action,string rowVersion,string? reason,CancellationToken ct=default)
    {
        if(actor==AppointmentActor.Patient&&action!="cancel")throw new ForbiddenException();
        var next=action switch { "confirm"=>AppointmentStatus.Confirmed,"reject"=>AppointmentStatus.Rejected,"cancel"=>AppointmentStatus.Cancelled,
            "complete"=>AppointmentStatus.Completed,"no-show"=>AppointmentStatus.NoShow,_=>throw new ValidationException("Thao tác không hợp lệ.")};
        ScheduleRules.Version(rowVersion);
        var note=action is "reject" or "cancel"?AppointmentRules.Reason(reason,true,500):null;
        var initial=await access.OwnedAsync(actor,id,false,ct);
        await access.MutateAsync(actor,initial.PatientId,initial.DoctorId,initial.SpecialtyId,id,[initial.TimeSlot.DoctorScheduleId],async()=>{
            var a=await access.OwnedAsync(actor,id,true,ct);ScheduleRules.Match(a.RowVersion,rowVersion);
            RequireTransition(a.Status,next);appointments.ExpectVersion(a,ScheduleRules.Version(rowVersion));
            var now=time.GetUtcNow().UtcDateTime;var start=clock.ToUtc(a.TimeSlot.DoctorSchedule.WorkDate,a.TimeSlot.StartTime);
            var end=clock.ToUtc(a.TimeSlot.DoctorSchedule.WorkDate,a.TimeSlot.EndTime);
            if(action=="confirm")
            {
                if(now>=start)throw new ConflictException("Lịch khám đã bắt đầu.","APPOINTMENT_ALREADY_STARTED");
                await validator.ValidateAsync(a.PatientId,a.DoctorId,a.SpecialtyId,a.TimeSlotId,null,a.Id,ct);
                a.ConfirmedAt=now;
            }
            if(action=="cancel")
            {
                if(!AppointmentRules.CanCancel(actor,a.Status,now,start,options))throw new ConflictException("Đã quá hạn hủy hoặc lịch đã bắt đầu.","CANCELLATION_DEADLINE_PASSED");
                a.CancellationReason=note;a.CancelledAt=now;
            }
            if(action is "complete" or "no-show")
            {
                if(now<end)throw new ConflictException("Chỉ xử lý khi khung giờ đã kết thúc.","APPOINTMENT_NOT_ENDED");
                if(action=="complete")a.CompletedAt=now;
            }
            await ChangeAsync(a,next,note,ct);await TouchAsync([a.TimeSlot.DoctorScheduleId],ct);
            var noticeKind=action switch { "confirm"=>BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.Confirmed,
                "reject"=>BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.Rejected,"cancel"=>BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.Cancelled,
                "complete"=>BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.Completed,_=>BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.NoShow };
            await NotifyAsync(noticeKind,actor,null,()=>a.Id,ct);return true;
        },ct);
        return await DetailAsync(actor,id,ct);
    }
    public async Task<AppointmentRescheduleResultDto> RescheduleAsync(AppointmentActor actor,int id,RescheduleAppointmentRequest r,CancellationToken ct=default)
    {
        if(actor==AppointmentActor.Doctor)throw new ForbiddenException();
        if(r.NewTimeSlotId<1)throw new ValidationException("Chọn khung giờ mới.");
        var reason=AppointmentRules.Reason(r.Reason,true);AppointmentRules.Fee(r.ExpectedConsultationFee);ScheduleRules.Version(r.RowVersion);
        var initial=await access.OwnedAsync(actor,id,false,ct);var target=await SlotAsync(r.NewTimeSlotId,ct);
        var created=await access.MutateAsync(actor,initial.PatientId,initial.DoctorId,initial.SpecialtyId,id,[initial.TimeSlot.DoctorScheduleId,target.DoctorScheduleId],async()=>{
            var a=await access.OwnedAsync(actor,id,true,ct);ScheduleRules.Match(a.RowVersion,r.RowVersion);
            RequireTransition(a.Status,AppointmentStatus.Rescheduled);
            if(!AppointmentRules.CanReschedule(actor,a.Status,time.GetUtcNow().UtcDateTime,clock.ToUtc(a.TimeSlot.DoctorSchedule.WorkDate,a.TimeSlot.StartTime),options))
                throw new ConflictException("Đã quá hạn đổi lịch.","RESCHEDULE_DEADLINE_PASSED");
            if(r.NewTimeSlotId==a.TimeSlotId)throw new ValidationException("Khung giờ mới phải khác khung giờ cũ.");
            var valid=await validator.ValidateAsync(a.PatientId,a.DoctorId,a.SpecialtyId,r.NewTimeSlotId,r.ExpectedConsultationFee,a.Id,ct);
            var code=await CodeAsync(valid.Slot.DoctorSchedule.WorkDate,ct);
            appointments.ExpectVersion(a,ScheduleRules.Version(r.RowVersion));
            await ChangeAsync(a,AppointmentStatus.Rescheduled,reason,ct);
            var n=await NewAsync(a.PatientId,a.DoctorId,a.SpecialtyId,valid.Slot,valid.Doctor.ConsultationFee,a.Reason,a.Id,ct,code);
            await TouchAsync([a.TimeSlot.DoctorScheduleId,valid.Slot.DoctorScheduleId],ct);
            await NotifyAsync(BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind.Rescheduled,actor,a.Id,()=>n.Id,ct);return n;
        },ct);
        return new(await DetailAsync(actor,id,ct),await DetailAsync(actor,created.Id,ct));
    }
    private async Task NotifyAsync(BookingCare.Application.DTOs.Notifications.AppointmentNoticeKind kind,AppointmentActor actor,int? oldId,Func<int> savedId,CancellationToken ct)
    {
        // Flush generated identities inside the SAME transaction, never commit before notification creation.
        await work.SaveChangesAsync(ct);
        await notificationHandler.HandleAsync(new(savedId(),kind,actor,access.CurrentId,oldId),ct);
    }
    private void RequireTransition(AppointmentStatus from,AppointmentStatus to)
    { if(!policy.CanTransition(from,to))throw new ConflictException("Không thể chuyển trạng thái lịch hẹn này.","INVALID_APPOINTMENT_TRANSITION"); }
    private async Task<TimeSlot> SlotAsync(int id,CancellationToken ct)=>await slots.GetWithScheduleAsync(id,cancellationToken:ct)??throw new NotFoundException("Không tìm thấy khung giờ.","TIME_SLOT_NOT_FOUND");
    private async Task<string> CodeAsync(DateOnly date,CancellationToken ct)
    {
        for(var i=0;i<5;i++){var code=codes.Generate(date);if(!await appointments.CodeExistsAsync(code,ct))return code;}
        throw new ConflictException("Không thể cấp mã lịch hẹn. Vui lòng thử lại bằng yêu cầu mới.","APPOINTMENT_CODE_CONFLICT");
    }
    private async Task<Appointment> NewAsync(int patientId,int doctorId,int specialtyId,TimeSlot slot,decimal fee,string? reason,int? from,CancellationToken ct,string? code=null)
    {
        var a=new Appointment{PatientId=patientId,DoctorId=doctorId,SpecialtyId=specialtyId,TimeSlotId=slot.Id,
            AppointmentCode=code??await CodeAsync(slot.DoctorSchedule.WorkDate,ct),ConsultationFee=fee,Reason=reason,RescheduledFromId=from,Status=AppointmentStatus.Pending};
        await appointments.AddAsync(a,ct);
        await HistoryAsync(a,null,AppointmentStatus.Pending,null,ct);return a;
    }
    private async Task ChangeAsync(Appointment a,AppointmentStatus next,string? note,CancellationToken ct)
    { var old=a.Status;a.Status=next;await HistoryAsync(a,old,next,note,ct); }
    private Task HistoryAsync(Appointment a,AppointmentStatus? old,AppointmentStatus next,string? note,CancellationToken ct)=>
        histories.AddAsync(new(){Appointment=a,OldStatus=old,NewStatus=next,ChangedByUserId=access.CurrentId,ChangedAt=time.GetUtcNow().UtcDateTime,Note=note},ct);
    private async Task TouchAsync(IEnumerable<int> ids,CancellationToken ct)
    {
        foreach(var id in ids.Distinct().Order())
        {
            var schedule=await schedules.GetByIdAsync(id,true,ct)??throw new NotFoundException("Không tìm thấy lịch.","SCHEDULE_NOT_FOUND");
            schedule.UpdatedAt=time.GetUtcNow().UtcDateTime;schedules.Update(schedule,s=>s.UpdatedAt);
        }
    }
    private AppointmentDto Map(AppointmentSnapshot a,AppointmentActor actor)=>AppointmentMappings.Map(a,actor,time.GetUtcNow().UtcDateTime,clock,options);
}
