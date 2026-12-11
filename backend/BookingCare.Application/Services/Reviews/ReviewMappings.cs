using BookingCare.Application.DTOs.Reviews;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Reviews;
public static class ReviewMappings
{
    public static ReviewDto Patient(ReviewSnapshot s)
    {
        var r=s.Review;var a=s.Appointment;var completed=a.Status==AppointmentStatus.Completed&&a.PatientActive;
        return new(r.Id,r.AppointmentId,a.AppointmentCode,a.DoctorId,a.DoctorName,a.DoctorAvatarUrl,a.SpecialtyName,
            r.Rating,r.Comment,r.DoctorReply,r.RepliedAt,r.ModerationStatus,r.ModerationReason,r.ModeratedAt,r.CreatedAt,r.UpdatedAt,
            r.IsDeleted,r.DeletedAt,ReviewVersion.Create(r),!r.IsDeleted&&completed&&ReviewModerationPolicy.CanEdit(r.ModerationStatus),!r.IsDeleted&&a.PatientActive,r.IsDeleted&&completed);
    }
    public static AdminReviewDto Admin(ReviewSnapshot s,int actor)=>new(Patient(s),s.Appointment.PatientId,s.Appointment.PatientName,s.Review.ModeratedByUserId,
        !s.Review.IsDeleted&&actor!=s.Appointment.PatientUserId&&actor!=s.Appointment.DoctorUserId&&s.Appointment.Status==AppointmentStatus.Completed&&s.Review.ModerationStatus!=ReviewModerationStatus.Rejected);
    public static DoctorReviewDto Doctor(ReviewSnapshot s)=>new(s.Review.Id,s.Review.Rating,s.Review.Comment,"Bệnh nhân ẩn danh",s.Review.DoctorReply,
        s.Review.RepliedAt,s.Review.CreatedAt,s.Review.UpdatedAt,ReviewVersion.Create(s.Review),s.Appointment.DoctorActive&&!s.Review.IsDeleted&&s.Review.ModerationStatus==ReviewModerationStatus.Published);
}
