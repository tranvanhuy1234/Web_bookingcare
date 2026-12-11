# Email Notification và retry

Dùng IEmailSender/SmtpEmailSender/EmailOptions sẵn có, không provider/package mới. Phương thức SendAsync bool cũ vẫn phục vụ password recovery. SendNotificationAsync trả Accepted, TransientFailure, PermanentFailure hoặc Unknown; adapter mặc định từ bool false thành Unknown để không tự retry trạng thái không rõ.

## Cổng bật và quyền gửi

EnableHostedWorkers=false và EnableEmailNotifications=false mặc định. Khi email tắt: creator đánh dấu NotRequired; email worker/processor không lấy ứng viên, không cần SMTP thật. Bật lại không chuyển lịch sử NotRequired thành Pending.

Nếu muốn gửi sau khi người dùng cho phép chính xác người nhận và dữ liệu, cấu hình Notification:AllowedEmailRecipients với danh sách địa chỉ đã được phép. Cần khớp case-insensitive, tài khoản active/chưa deleted và type eligible. Không coi email DB chưa xác minh là bằng chứng đồng ý gửi. Policy recheck ngay trước gửi; bỏ recipient khỏi allow-list làm terminal NotRequired. Không bật lại email verification bắt buộc.

Startup validate interval/batch/retry/reminder/allow-list; email bật đòi allow-list không rỗng và SMTP Host/Port/SenderEmail/timeout hợp lệ, TLS (trừ loopback localhost ở Development). Chứng thực SMTP và khả năng nhận mail chỉ kiểm tra được qua kết nối thật được phép, không được suy ra từ startup.

## Nội dung và trạng thái

Created, Confirmed, Cancelled, Rejected, Rescheduled, Reminder có thể gửi email. Completed/NoShow và enum Chat/Review ngoài phạm vi chỉ in-app. Dùng một template tiếng Việt tối giản cho các loại: thương hiệu BookingCare, thông báo có cập nhật và liên kết login trên Frontend:BaseUrl tin cậy. Không đưa tên người bệnh, bác sĩ, chuyên khoa, ngày/giờ, mã lịch, lý do khám/hủy hoặc token vào mail. Multipart plain text + HTML được encode URL.

| EmailStatus | Ý nghĩa trong giai đoạn10 |
|---|---|
| NotRequired (0) | Không cần gửi hoặc policy đã chặn tự gửi lại, gồm lỗi permanent/unknown |
| Pending (1) | Được chọn gửi ban đầu; RetryCount=0 |
| Sent (2) | SMTP accepted; EmailSentAt UTC; không phải inbox/read receipt |
| Failed (3) | Thất bại tạm thời được phép retry, hoặc đã hết retry |

Một lần ban đầu, sau đó tối đa3 retry: số RetryCount=0 ở lần ban đầu, tăng1/2/3 ngay trước từng retry thực sự. Default tổng tối đa4 attempts. MaxEmailRetries=0 vẫn gửi lần đầu. Candidate lấy Pending hoặc Failed&&RetryCount<max. SMTP4xx transient; 5xx permanent; timeout/mất phản hồi không biết accepted hay chưa là Unknown. Permanent/Unknown chuyển NotRequired và không retry tự động; giữ RetryCount đúng số lần retry đã thực hiện.

Đây là quyết định biểu diễn terminal do schema không có FailureReason/NextAttempt/Sending/Processing. Không dùng RetryCount giả đạt max để đánh dấu terminal. Không thêm column/enum. Đổi lại UI/API cá nhân không phân biệt lý do NotRequired; không có admin email console hoặc tự retry hàng loạt.

Reminder đã hủy/đổi/bắt đầu hoặc sibling due mới hơn bị loại ở cả dispatch/email. Draft vô hiệu giữ unpublished và không gửi, không xóa lịch sử.

## Race và giới hạn

Không giữ SQL transaction/app lock trong SMTP. Chỉ hỗ trợ một instance; eligibility có thể đổi sau re-read. SMTP accepted rồi DB Save lỗi hoặc crash có thể khiến lần chạy sau gửi lại. Cancellation ngoài host có thể khiến trạng thái lần gửi chưa được lưu. Không tuyên bố exactly-once và không tự retry ngay khi kết quả Unknown đã lưu. Chưa chạy SMTP thật, không có mật khẩu SMTP trong source/tài liệu.

## Cấu hình

Giữ Email:Host/Port/SenderEmail/SenderName/EnableSsl/TimeoutSeconds hiện có. Username/Password đặt qua user-secrets hoặc secret store/env của máy, không commit. Notification__EnableEmailNotifications=true chỉ sau khi được phép; Notification__AllowedEmailRecipients__0 là địa chỉ được phép; Notification__EnableHostedWorkers=true mới chạy nền. Cả Development và Production mặc định email tắt. Worker công bố vẫn hoạt động nếu email tắt và EnableHostedWorkers được bật.

Unit fake kiểm tra off/no permission/type/sent/NotRequired/ineligible, initial+3 retry, no transaction trong sender và mapping Accepted/transient/permanent/unknown. Không có thư nào được gửi trong các test này.
