using BookingCare.Application.DTOs.Reviews;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Application.Interfaces.Services;
namespace BookingCare.Application.Services.Reviews;
public sealed class ReviewNotificationHandler(INotificationCreator creator):IReviewNotificationHandler
{
    public async Task HandleAsync(ReviewNoticeEvent e,CancellationToken ct=default)
    {
        var key=$"Review:{e.ReviewId}:{e.Kind}:{e.Version}:{e.PatientUserId}";
        await creator.CreateReviewAsync(e,e.PatientUserId,false,key,ct);
        if(e.Kind==ReviewNoticeKind.Approved&&e.DoctorUserId!=e.PatientUserId)
            await creator.CreateReviewAsync(e,e.DoctorUserId,true,$"Review:{e.ReviewId}:FirstPublished:{e.DoctorUserId}",ct);
    }
}
