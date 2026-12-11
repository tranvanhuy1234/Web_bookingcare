using System.Globalization;
using BookingCare.Application.DTOs.Notifications;
using BookingCare.Application.Interfaces.Notifications;
using BookingCare.Domain.Enums;
namespace BookingCare.Application.Services.Notifications;
public sealed class NotificationTemplateFactory : INotificationTemplateFactory
{
    public NotificationTemplate CreateChat(long conversationId)=>new(NotificationType.NewMessage,"Bạn có tin nhắn mới",
        "Bạn có một tin nhắn mới trong cuộc trò chuyện liên quan đến lịch khám. Vui lòng đăng nhập để xem chi tiết.","Conversation",conversationId.ToString(CultureInfo.InvariantCulture));
    public NotificationTemplate CreateReview(BookingCare.Application.DTOs.Reviews.ReviewNoticeEvent notice,bool doctor)
    {
        var title=doctor?"Bạn có đánh giá mới":notice.Kind switch {
            BookingCare.Application.DTOs.Reviews.ReviewNoticeKind.Approved or BookingCare.Application.DTOs.Reviews.ReviewNoticeKind.Published=>"Đánh giá của bạn đã được công bố",
            BookingCare.Application.DTOs.Reviews.ReviewNoticeKind.Rejected=>"Đánh giá chưa được phê duyệt",
            BookingCare.Application.DTOs.Reviews.ReviewNoticeKind.Hidden=>"Đánh giá của bạn đã được ẩn",
            _=>"Bác sĩ đã phản hồi đánh giá"
        };
        return new(doctor?NotificationType.NewReview:NotificationType.System,title,
            doctor?"Một bệnh nhân đã gửi đánh giá về trải nghiệm khám bệnh. Vui lòng xem trong trang quản lý đánh giá.":"Đánh giá của bạn có cập nhật mới. Vui lòng đăng nhập để xem chi tiết.",
            doctor?"Review.Doctor":"Review.Patient",notice.ReviewId.ToString(CultureInfo.InvariantCulture));
    }
    public NotificationTemplate Create(AppointmentNoticeContext a,AppointmentNoticeKind kind,bool doctor,bool reminder)
    {
        var date=a.WorkDate.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture);
        var time=a.StartTime.ToString("HH:mm",CultureInfo.InvariantCulture);
        if(reminder)return new(NotificationType.AppointmentReminder,"Nhắc lịch khám",$"Bạn có lịch khám vào {date} lúc {time}. Vui lòng đến đúng giờ.","Appointment.Patient",a.Id.ToString(CultureInfo.InvariantCulture));
        var (type,title)=kind switch {
            AppointmentNoticeKind.Created=>(NotificationType.AppointmentCreated,doctor?"Bạn có lịch hẹn mới":"Đặt lịch khám thành công"),
            AppointmentNoticeKind.Confirmed=>(NotificationType.AppointmentConfirmed,"Lịch khám đã được xác nhận"),
            AppointmentNoticeKind.Rejected=>(NotificationType.AppointmentRejected,"Lịch khám đã bị từ chối"),
            AppointmentNoticeKind.Cancelled=>(NotificationType.AppointmentCancelled,"Lịch khám đã bị hủy"),
            AppointmentNoticeKind.Rescheduled=>(NotificationType.AppointmentRescheduled,"Lịch khám đã được thay đổi"),
            AppointmentNoticeKind.Completed=>(NotificationType.AppointmentCompleted,"Lịch khám đã hoàn thành"),
            _=>(NotificationType.System,"Cập nhật trạng thái lịch khám")
        };
        var content=kind switch {
            AppointmentNoticeKind.Created=>doctor?$"Bạn có lịch khám mới vào {date} lúc {time}. Vui lòng kiểm tra và xác nhận.":$"Lịch hẹn {a.Code} đã được tạo. Vui lòng chờ bác sĩ xác nhận.",
            AppointmentNoticeKind.Rescheduled=>$"Lịch khám mới diễn ra vào {date} lúc {time} và đang chờ xác nhận.",
            AppointmentNoticeKind.NoShow=>$"Lịch hẹn {a.Code} đã được đánh dấu không đến khám.",
            _=>$"Lịch hẹn {a.Code} có cập nhật mới. Vui lòng kiểm tra chi tiết trong tài khoản."
        };
        return new(type,title,content,(kind==AppointmentNoticeKind.NoShow?"AppointmentNoShow.":"Appointment.")+(doctor?"Doctor":"Patient"),a.Id.ToString(CultureInfo.InvariantCulture));
    }
}
