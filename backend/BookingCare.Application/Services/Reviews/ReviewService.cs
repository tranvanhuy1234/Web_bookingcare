using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Repositories;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Reviews;
public sealed class ReviewService(IReviewRepository reviews,IDoctorRepository doctors,ReviewAccess access):IReviewService
{
    public async Task<ReviewEligibilityDto> GetReviewEligibilityAsync(int appointmentId,CancellationToken ct=default)
    {
        ReviewValidation.Id(appointmentId);var scope=await access.ScopeAsync(ReviewAudience.Patient,false,ct);
        var a=await reviews.GetAppointmentContextAsync(appointmentId,ct)??throw new NotFoundException("Không tìm thấy lịch hẹn.","APPOINTMENT_NOT_FOUND");
        if(a.PatientId!=scope.ProfileId)throw new NotFoundException("Không tìm thấy lịch hẹn.","APPOINTMENT_NOT_FOUND");
        var r=await reviews.GetByAppointmentIdAsync(appointmentId,true,cancellationToken:ct);
        var allowed=a.Status==AppointmentStatus.Completed&&a.PatientActive;
        return new(appointmentId,allowed&&r is null,r?.Id,allowed&&r is {IsDeleted:false}&&ReviewModerationPolicy.CanEdit(r.ModerationStatus),
            allowed&&r is {IsDeleted:true},!a.PatientActive?"PATIENT_NOT_ELIGIBLE":a.Status!=AppointmentStatus.Completed?"APPOINTMENT_NOT_COMPLETED":
            r?.ModerationStatus==ReviewModerationStatus.Hidden?"REVIEW_HIDDEN":r is null||r.IsDeleted?null:"REVIEW_ALREADY_EXISTS");
    }
    public async Task<ReviewWriteResult> CreateReviewAsync(CreateReviewRequest request,CancellationToken ct=default)
    {
        ReviewValidation.Id(request.AppointmentId);var comment=ReviewValidation.Content(request.Rating,request.Comment);
        await access.ScopeAsync(ReviewAudience.Patient,true,ct);var restored=false;
        var id=await access.WriteAsync(ReviewAudience.Patient,request.AppointmentId,null,null,async (r,a)=>{
            ReviewAccess.Completed(a);
            if(r is {IsDeleted:false})throw new ConflictException("Lịch hẹn đã có đánh giá.","REVIEW_ALREADY_EXISTS");
            if(r is null){r=new(){AppointmentId=a.Id,CreatedAt=access.Now};await reviews.AddAsync(r,ct);}
            else {restored=true;r.IsDeleted=false;r.DeletedAt=null;access.Touch(r);}
            r.Rating=request.Rating;r.Comment=comment;r.DoctorReply=null;r.RepliedAt=null;
            if(r.ModerationStatus!=ReviewModerationStatus.Hidden)ResetModeration(r);
            return new(r);
        },ct);
        return new(await GetMyReviewByIdAsync(id,ct),restored);
    }
    internal static void ResetModeration(Review r)
    {r.ModerationStatus=ReviewModerationStatus.Pending;r.ModeratedByUserId=null;r.ModeratedAt=null;r.ModerationReason=null;}
    public async Task<ReviewDto> UpdateReviewAsync(int id,UpdateReviewRequest request,CancellationToken ct=default)
    {
        var comment=ReviewValidation.Content(request.Rating,request.Comment);
        await access.ChangeAsync(ReviewAudience.Patient,id,request.ExpectedVersion,(r,a)=>{
            ReviewAccess.Available(r);ReviewAccess.Completed(a);
            if(!ReviewModerationPolicy.CanEdit(r.ModerationStatus))throw new ConflictException("Đánh giá đang bị ẩn, cần quản trị viên xem xét.","REVIEW_HIDDEN");
            if(r.Rating==request.Rating&&r.Comment==comment)return Task.FromResult(new ReviewChange(r,false));
            r.Rating=request.Rating;r.Comment=comment;ResetModeration(r);r.DoctorReply=null;r.RepliedAt=null;access.Touch(r);
            return Task.FromResult(new ReviewChange(r));
        },ct);
        return await GetMyReviewByIdAsync(id,ct);
    }
    public async Task DeleteReviewAsync(int id,string expectedVersion,CancellationToken ct=default)
    {
        await access.ChangeAsync(ReviewAudience.Patient,id,expectedVersion,(r,a)=>{
            if(r.IsDeleted)return Task.FromResult(new ReviewChange(r,false));
            r.IsDeleted=true;r.DeletedAt=access.Now;access.Touch(r);return Task.FromResult(new ReviewChange(r));
        },ct);
    }
    public async Task<PagedResult<ReviewDto>> GetMyReviewsAsync(ReviewQueryParams q,CancellationToken ct=default)
    {var p=await access.PageAsync(ReviewAudience.Patient,q,ct);return new(p.Items.Select(ReviewMappings.Patient).ToList(),q.Pagination,p.TotalCount);}
    public async Task<ReviewDto> GetMyReviewByIdAsync(int id,CancellationToken ct=default)=>ReviewMappings.Patient(await access.ReadAsync(ReviewAudience.Patient,id,ct));
    public async Task<PagedResult<DoctorReviewDto>> GetDoctorReviewsAsync(ReviewQueryParams q,CancellationToken ct=default)
    {var p=await access.PageAsync(ReviewAudience.Doctor,q,ct);return new(p.Items.Select(ReviewMappings.Doctor).ToList(),q.Pagination,p.TotalCount);}
    public async Task<DoctorReviewDto> GetDoctorReviewByIdAsync(int id,CancellationToken ct=default)=>ReviewMappings.Doctor(await access.ReadAsync(ReviewAudience.Doctor,id,ct));
    public async Task<PagedResult<PublicReviewDto>> GetPublishedReviewsAsync(int doctorId,ReviewQueryParams q,CancellationToken ct=default)
    {
        ReviewValidation.Id(doctorId);ReviewValidation.Query(q);
        if(!await doctors.IsPublicEligibleAsync(doctorId,ct))throw new NotFoundException("Không tìm thấy bác sĩ.","DOCTOR_NOT_FOUND");
        return await reviews.SearchPublishedAsync(doctorId,q,ct);
    }
}
