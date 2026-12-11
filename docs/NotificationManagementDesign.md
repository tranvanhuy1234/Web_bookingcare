# Thiết kế Notification Management — giai đoạn 10

Ngày cập nhật: 10/12/2026. Phạm vi 32 chức năng NOT01–NOT32, 5 REST endpoint, một Hub và hai worker. Không triển khai Chat, Review, Audit Log hay Dashboard mới.

## Kiến trúc và luồng tạo

Domain giữ nguyên Notification, NotificationType, EmailDeliveryStatus và EF mapping. Application có NotificationService, NotificationCreator, NotificationTemplateFactory, AppointmentNotificationHandler, ReminderScheduler, NotificationDispatcher, EmailNotificationProcessor, NotificationEmailPolicy và NotificationEmailTemplateFactory. Infrastructure cung cấp NotificationRepository, SMTP adapter và worker. API cung cấp controller, hub, registry kết nối và SignalR adapter. Không thêm mediator/event bus hoặc public IQueryable.

AppointmentService dùng cấu trúc AppointmentNoticeEvent (kind, actor, actorUserId, appointmentId, oldAppointmentId). Trong transaction hiện có:

1. Kiểm tra nghiệp vụ, thay đổi Appointment/History và cập nhật slot/schedule như giai đoạn 9.
2. SaveChanges để nhận ID thật, vẫn chưa commit.
3. Handler lấy snapshot tối thiểu từ repository, xác định người nhận và tạo draft/reminder.
4. SaveChanges cuối trong AppointmentAccess rồi commit một lần.
5. Worker độc lập mới công bố/gửi tín hiệu/email.

NotificationCreator không save/commit, không gửi mạng. Lỗi tạo/lưu thông báo làm transaction lịch hẹn rollback. Fake test kiểm tra lời gọi và rollback; chưa kiểm chứng rollback SQL thực tế.

## Người nhận

| Sự kiện/actor | Patient | Doctor |
|---|---|---|
| Created | Có | Có |
| Confirm/Reject bởi Doctor | Có | Không |
| Confirm/Reject bởi Admin | Có | Có |
| Cancel bởi Patient/Admin | Có | Có |
| Cancel bởi Doctor | Có | Không |
| Reschedule bởi Patient/Admin | Có | Có |
| Complete/NoShow | Có | Không |
| Reminder | Có | Không |

Một User kiêm Patient/Doctor chỉ nhận một bản/sự kiện, ưu tiên reference Patient. Actor lấy từ nghiệp vụ server, không nhận tùy ý từ request thông báo. NoShow dùng enum System và ReferenceType AppointmentNoShow.Patient; không sửa enum. Reschedule chỉ phát một kind Rescheduled trên lịch mới, không phát Created phụ.

## Deduplication

Key thường: Appointment:{id}:{kind}:{user}. Reminder: Appointment:{id}:Reminder24H:{user} và Reminder2H. Reschedule: Appointment:{old}:Rescheduled:{new}:{user}. HashSet scoped tránh bản trùng đang staged; SQL transaction app lock theo SHA256(key), kiểm tra key đã lưu và unique filtered index hiện có bảo vệ lớp persistence. Khóa theo thứ tự sau khóa nghiệp vụ lịch hẹn. Lỗi unique index Notification được ánh xạ NOTIFICATION_DUPLICATE/409; không nuốt lỗi rồi tiếp tục context hỏng. Không cập nhật/xóa lịch sử thông báo để tránh trùng.

## Thời gian và hiển thị

CreatedAt là thời điểm tạo. ScheduledAt null cho sự kiện tức thời, UTC cho reminder. PublishedAt null là draft; PublishedAt chỉ là thời điểm mở quyền xem qua REST, không phải xác nhận SignalR/SMTP/inbox. Mọi GET/count/read chỉ thao tác User hiện tại, PublishedAt <= now và ScheduledAt null hoặc <= now. Filter ngày theo PublishedAt trong timezone phòng khám, chuyển UTC theo khoảng [from, to+1 ngày).

Id long luôn là chuỗi JSON/SignalR/React key; không chuyển Number. AppointmentId vẫn int. DTO không lộ UserId, email, email state/retry/key hay session. MarkRead giữ ReadAt lần đầu; MarkAll là conditional ExecuteUpdate trong transaction ngắn, không tải toàn bộ rows và không save dư sau ExecuteUpdate.

## Reminder

Chỉ khi chuyển Confirmed mới tạo mốc 24h/2h còn ở tương lai hoặc đúng now, và giờ khám phải > now. Xác nhận còn 5h: chỉ có 2h; còn 1h: không tạo. Dùng ScheduleClock/timezone Asia/Ho_Chi_Minh, không dùng timer riêng từng Appointment.

Truy vấn xử lý loại reminder nếu lịch không còn Confirmed hoặc đã bắt đầu. Không xóa/sửa lịch sử. Draft mất hiệu lực giữ PublishedAt null và luôn bị loại khỏi dispatch/email. Khi catch-up sau downtime, NOT EXISTS reminder cùng appointment/user có ScheduledAt mới hơn và đã đến hạn; xét cả sibling đã published để mốc cũ không xuất hiện lại vòng sau. Mỗi recipient/appointment chỉ xử lý mốc due mới nhất. Nếu lịch đã bắt đầu thì không catch-up.

## Concurrency và giới hạn

Dispatcher lấy cùng khóa Administration mà writer Appointment dùng trước khi re-read eligibility/publish, save/commit rồi mới SignalR. Các writer vẫn giữ thứ tự khóa giai đoạn 9; không thêm SQL transaction bao SMTP. Query candidate lọc eligibility trước Take(50), tránh draft vô hiệu chiếm cả batch.

Chỉ hỗ trợ một backend instance; hai worker chạy tuần tự trong từng worker, fresh scope mỗi item, không giữ DbContext singleton. Email có thể bị thay đổi eligibility sau lần re-read sát SMTP; không thể bảo đảm gửi chính xác một lần nếu SMTP accepted nhưng process crash trước lưu Sent. Xem EmailNotificationDesign.md. Không thay rowversion/schema/migration, không có distributed queue/backplane.

Worker mặc định tắt bằng EnableHostedWorkers=false để không tự xử lý dữ liệu chính trong phiên phát triển. Muốn công bố dữ liệu được phép, người vận hành bật rõ cấu hình này; Email vẫn tắt riêng. Không có endpoint tạo/xóa/publish thủ công.
