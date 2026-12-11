using BookingCare.Application.Exceptions;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Reviews;
public sealed class ReviewModerationPolicy
{
    public ReviewModerationStatus Next(ReviewModerationStatus current,string action)=> (current,action) switch
    {
        (ReviewModerationStatus.Pending,"approve")=>ReviewModerationStatus.Published,
        (ReviewModerationStatus.Pending,"reject")=>ReviewModerationStatus.Rejected,
        (ReviewModerationStatus.Published,"hide")=>ReviewModerationStatus.Hidden,
        (ReviewModerationStatus.Hidden,"publish")=>ReviewModerationStatus.Published,
        _=>throw new ConflictException("Không thể chuyển trạng thái kiểm duyệt này.","INVALID_MODERATION_TRANSITION")
    };
    public static bool CanEdit(ReviewModerationStatus status)=>status is ReviewModerationStatus.Pending or ReviewModerationStatus.Published or ReviewModerationStatus.Rejected;
}
