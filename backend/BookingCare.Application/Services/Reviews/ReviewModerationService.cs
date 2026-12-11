using BookingCare.Application.Interfaces.Auditing;
using BookingCare.Application.Constants;
using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Exceptions;
using BookingCare.Application.Interfaces.Services;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Services.Reviews;
public sealed class ReviewModerationService(ReviewAccess access,ReviewModerationPolicy policy,IAuditLogWriter? audit=null):IReviewModerationService
{
    public async Task<PagedResult<AdminReviewDto>> GetReviewsAsync(ReviewQueryParams q,CancellationToken ct=default)
    {var p=await access.PageAsync(ReviewAudience.Admin,q,ct);var actor=(await access.ScopeAsync(ReviewAudience.Admin,false,ct)).UserId;return new(p.Items.Select(s=>ReviewMappings.Admin(s,actor)).ToList(),q.Pagination,p.TotalCount);}
    public async Task<AdminReviewDto> GetReviewByIdAsync(int id,CancellationToken ct=default)
    {var s=await access.ReadAsync(ReviewAudience.Admin,id,ct);return ReviewMappings.Admin(s,(await access.ScopeAsync(ReviewAudience.Admin,false,ct)).UserId);}
    public async Task<AdminReviewDto> ModerateAsync(int id,string action,string expectedVersion,string? reason,CancellationToken ct=default)
    {
        var note=action is "reject" or "hide"?ReviewValidation.Reason(reason):null;
        await access.ChangeAsync(ReviewAudience.Admin,id,expectedVersion,async (r,a)=>{
            ReviewAccess.Available(r);ReviewAccess.Completed(a);
            var actor=(await access.ScopeAsync(ReviewAudience.Admin,true,ct)).UserId;
            if(actor==a.PatientUserId||actor==a.DoctorUserId)throw new ForbiddenException("Không được kiểm duyệt đánh giá của mình hoặc dành cho hồ sơ bác sĩ của mình.","MODERATION_CONFLICT_OF_INTEREST");
            r.ModerationStatus=policy.Next(r.ModerationStatus,action);audit?.Describe(r,action switch{"approve"=>AuditActions.Approved,"reject"=>AuditActions.Rejected,"hide"=>AuditActions.Hidden,_=>AuditActions.Published});r.ModeratedByUserId=actor;r.ModeratedAt=access.Now;r.ModerationReason=note;access.Touch(r);
            var kind=action switch{"approve"=>ReviewNoticeKind.Approved,"reject"=>ReviewNoticeKind.Rejected,"hide"=>ReviewNoticeKind.Hidden,_=>ReviewNoticeKind.Published};
            return new ReviewChange(r,true,kind);
        },ct);
        return await GetReviewByIdAsync(id,ct);
    }
}
