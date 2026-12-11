using BookingCare.Domain.Entities;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.DTOs.Reviews;
public sealed record CreateReviewRequest(int AppointmentId,int Rating,string? Comment);
public sealed record UpdateReviewRequest(int Rating,string? Comment,string ExpectedVersion);
public sealed record ReviewVersionRequest(string ExpectedVersion);
public sealed record ReviewReasonRequest(string Reason,string ExpectedVersion);
public sealed record ReviewReplyRequest(string Reply,string ExpectedVersion);
public enum ReviewAudience { Patient,Doctor,Admin }
public sealed record ReviewScope(ReviewAudience Audience,int? ProfileId,int UserId);
public sealed record ReviewAppointmentContext(int Id,AppointmentStatus Status,int PatientId,int PatientUserId,bool PatientActive,string PatientName,
    int DoctorId,int DoctorUserId,string DoctorName,string? DoctorAvatarUrl,string AppointmentCode,string SpecialtyName,bool DoctorActive=true);
public sealed record ReviewSnapshot(Review Review,ReviewAppointmentContext Appointment);
public sealed record ReviewDto(int Id,int AppointmentId,string AppointmentCode,int DoctorId,string DoctorName,string? DoctorAvatarUrl,string SpecialtyName,
    int Rating,string? Comment,string? DoctorReply,DateTime? RepliedAt,ReviewModerationStatus ModerationStatus,string? ModerationReason,
    DateTime? ModeratedAt,DateTime CreatedAt,DateTime? UpdatedAt,bool IsDeleted,DateTime? DeletedAt,string ExpectedVersion,bool CanEdit,bool CanDelete,bool CanRestore);
public sealed record AdminReviewDto(ReviewDto Review,int PatientId,string PatientName,int? ModeratedByUserId,bool CanModerate);
public sealed record DoctorReviewDto(int Id,int Rating,string? Comment,string ReviewerDisplayName,string? DoctorReply,DateTime? RepliedAt,
    DateTime CreatedAt,DateTime? UpdatedAt,string ExpectedVersion,bool CanReply);
public sealed record PublicReviewDto(int Id,int Rating,string? Comment,string ReviewerDisplayName,string? DoctorReply,DateTime? RepliedAt,DateTime CreatedAt,bool IsVerifiedReview);
public sealed record DoctorRatingSummaryDto(int DoctorId,double? AverageRating,int TotalReviews,int FiveStarCount,int FourStarCount,int ThreeStarCount,int TwoStarCount,int OneStarCount)
{
    public static DoctorRatingSummaryDto Empty(int doctorId)=>new(doctorId,null,0,0,0,0,0,0);
}
public sealed record ReviewEligibilityDto(int AppointmentId,bool CanReview,int? ExistingReviewId,bool CanEdit,bool CanRestore,string? ReasonCode);
public sealed record ReviewWriteResult(ReviewDto Review,bool Restored);
public enum ReviewNoticeKind { Approved,Rejected,Hidden,Published,ReplyCreated }
public sealed record ReviewNoticeEvent(int ReviewId,int AppointmentId,int PatientUserId,int DoctorUserId,ReviewNoticeKind Kind,string Version);
