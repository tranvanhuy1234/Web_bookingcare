using BookingCare.Application.Common.Pagination;
using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Models.Queries;
namespace BookingCare.Application.Interfaces.Services;
public interface IReviewService
{
    Task<ReviewEligibilityDto> GetReviewEligibilityAsync(int appointmentId,CancellationToken ct=default);
    Task<ReviewWriteResult> CreateReviewAsync(CreateReviewRequest request,CancellationToken ct=default);
    Task<ReviewDto> UpdateReviewAsync(int id,UpdateReviewRequest request,CancellationToken ct=default);
    Task DeleteReviewAsync(int id,string expectedVersion,CancellationToken ct=default);
    Task<PagedResult<ReviewDto>> GetMyReviewsAsync(ReviewQueryParams query,CancellationToken ct=default);
    Task<ReviewDto> GetMyReviewByIdAsync(int id,CancellationToken ct=default);
    Task<PagedResult<DoctorReviewDto>> GetDoctorReviewsAsync(ReviewQueryParams query,CancellationToken ct=default);
    Task<DoctorReviewDto> GetDoctorReviewByIdAsync(int id,CancellationToken ct=default);
    Task<PagedResult<PublicReviewDto>> GetPublishedReviewsAsync(int doctorId,ReviewQueryParams query,CancellationToken ct=default);
}
public interface IReviewModerationService
{
    Task<PagedResult<AdminReviewDto>> GetReviewsAsync(ReviewQueryParams query,CancellationToken ct=default);
    Task<AdminReviewDto> GetReviewByIdAsync(int id,CancellationToken ct=default);
    Task<AdminReviewDto> ModerateAsync(int id,string action,string expectedVersion,string? reason,CancellationToken ct=default);
}
public interface IReviewReplyService
{
    Task<DoctorReviewDto> CreateReplyAsync(int id,ReviewReplyRequest request,CancellationToken ct=default);
    Task<DoctorReviewDto> UpdateReplyAsync(int id,ReviewReplyRequest request,CancellationToken ct=default);
    Task DeleteReplyAsync(int id,string expectedVersion,CancellationToken ct=default);
}
public interface IRatingService
{
    Task<DoctorRatingSummaryDto> GetDoctorRatingSummaryAsync(int? publicDoctorId,CancellationToken ct=default);
}
public interface IReviewNotificationHandler { Task HandleAsync(ReviewNoticeEvent notice,CancellationToken ct=default); }
