using BookingCare.Application.Common;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Persistence;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Application.Services.Users;
using BookingCare.Domain.Entities;
namespace BookingCare.Application.Services.Reviews;
public sealed record ReviewChange(Review Review,bool Changed=true,ReviewNoticeKind? Notice=null);
public sealed class ReviewAccess(IReviewRepository reviews,IAppointmentRepository appointments,IPatientRepository patients,IDoctorRepository doctors,
    IUserRepository users,IAuthSecurityStore security,UserManagementGuard guard,IUnitOfWork work,IReviewPersistenceErrors errors,
    IReviewNotificationHandler notices,ScheduleClock clock,TimeProvider time)
{
    public async Task<ReviewScope> ScopeAsync(ReviewAudience actor,bool writing,CancellationToken ct)
    {
        var user=await guard.CurrentAsync(ct);
        if(!user.UserRoles.Any(r=>r.Role.Name==actor.ToString()))throw new ForbiddenException();
        if(actor==ReviewAudience.Admin)return new(actor,null,user.Id);
        if(actor==ReviewAudience.Patient)
        {
            var p=await patients.GetByUserIdAsync(user.Id,true,cancellationToken:ct)??throw new ForbiddenException("Không có hồ sơ bệnh nhân.");
            if(writing&&!p.IsActive)throw new ForbiddenException("Hồ sơ bệnh nhân chưa hoạt động.");
            return new(actor,p.Id,user.Id);
        }
        var d=await doctors.GetByUserIdAsync(user.Id,true,cancellationToken:ct)??throw new ForbiddenException("Không có hồ sơ bác sĩ.");
        if(writing&&(!d.IsActive||d.IsDeleted))throw new ForbiddenException("Hồ sơ bác sĩ chưa hoạt động.");
        return new(actor,d.Id,user.Id);
    }
    public static NotFoundException Missing()=>new("Không tìm thấy đánh giá.","REVIEW_NOT_FOUND");
    public static void Own(ReviewAppointmentContext a,ReviewScope scope)
    {if(scope.Audience==ReviewAudience.Patient&&a.PatientId!=scope.ProfileId||scope.Audience==ReviewAudience.Doctor&&a.DoctorId!=scope.ProfileId)throw Missing();}
    public async Task<ReviewSnapshot> ReadAsync(ReviewAudience actor,int id,CancellationToken ct)
    {
        ReviewValidation.Id(id);var scope=await ScopeAsync(actor,false,ct);
        return await reviews.GetSnapshotAsync(id,scope,ct)??throw Missing();
    }
    public async Task<PagedResult<ReviewSnapshot>> PageAsync(ReviewAudience actor,ReviewQueryParams q,CancellationToken ct)
    {
        ReviewValidation.Query(q,actor==ReviewAudience.Admin);var scope=await ScopeAsync(actor,false,ct);
        var range=Range(q);return await reviews.SearchReviewsAsync(scope,q,range.From,range.To,ct);
    }
    public (DateTime? From,DateTime? To) Range(ReviewQueryParams q)=>
        (q.FromDate.HasValue?clock.ToUtc(q.FromDate.Value,TimeOnly.MinValue):null,
         q.ToDate.HasValue?clock.ToUtc(q.ToDate.Value.AddDays(1),TimeOnly.MinValue):null);
    public async Task<int> ChangeAsync(ReviewAudience actor,int id,string version,Func<Review,ReviewAppointmentContext,Task<ReviewChange>> change,CancellationToken ct)
    {
        ReviewVersion.Validate(version);var hint=await ReadAsync(actor,id,ct);
        return await WriteAsync(actor,hint.Review.AppointmentId,id,version,async (r,a)=>await change(r??throw Missing(),a),ct);
    }
    public async Task<int> WriteAsync(ReviewAudience actor,int appointmentId,int? reviewId,string? version,
        Func<Review?,ReviewAppointmentContext,Task<ReviewChange>> action,CancellationToken ct)
    {
        try
        {
            await work.BeginTransactionAsync(cancellationToken:ct);
            // Same global/appointment lock order as existing Appointment/Profile writers.
            await users.LockAdministrationAsync(ct);await appointments.LockAsync(appointmentId,ct);
            var a=await reviews.GetAppointmentContextAsync(appointmentId,ct)??throw new NotFoundException("Không tìm thấy lịch hẹn.","APPOINTMENT_NOT_FOUND");
            foreach(var id in new[]{guard.CurrentId,a.PatientUserId,a.DoctorUserId}.Distinct().Order())await security.LockUserAsync(id,ct);
            var scope=await ScopeAsync(actor,true,ct);Own(a,scope);
            var current=await reviews.GetByAppointmentIdAsync(appointmentId,true,true,ct);
            if(reviewId.HasValue)
            {
                if(current is null||current.Id!=reviewId)throw Missing();
                if(actor==ReviewAudience.Doctor&&(current.IsDeleted||current.ModerationStatus!=Domain.Enums.ReviewModerationStatus.Published))throw Missing();
                ReviewVersion.Expect(current,version!);
            }
            var result=await action(current,a);
            if(result.Changed)
            {
                await work.SaveChangesAsync(ct); // Includes timestamp interceptor; final persisted values identify the event.
                if(result.Notice.HasValue)
                {
                    await notices.HandleAsync(new(result.Review.Id,appointmentId,a.PatientUserId,a.DoctorUserId,result.Notice.Value,ReviewVersion.Create(result.Review)),ct);
                    await work.SaveChangesAsync(ct);
                }
            }
            await work.CommitTransactionAsync(ct);return result.Review.Id;
        }
        catch(Exception e)
        {
            if(work.HasActiveTransaction){try{await work.RollbackTransactionAsync(CancellationToken.None);}catch{}}
            var code=errors.ConflictCode(e);
            if(code is not null)throw new ConflictException("Dữ liệu đã thay đổi hoặc đang được xử lý. Vui lòng tải lại.",code);
            throw;
        }
    }
    public DateTime Now=>time.GetUtcNow().UtcDateTime;
    public static void Available(Review r){if(r.IsDeleted)throw new ConflictException("Đánh giá đã xóa.","REVIEW_DELETED");}
    public static void Completed(ReviewAppointmentContext a){if(a.Status!=Domain.Enums.AppointmentStatus.Completed)throw new ConflictException("Chỉ đánh giá lịch khám đã hoàn thành.","APPOINTMENT_NOT_COMPLETED");}
    public void Touch(Review r)
    {
        var previous=r.UpdatedAt??r.CreatedAt;var now=Now;
        r.UpdatedAt=now>previous?now:previous.AddTicks(1);
    }
}
