# Thiết kế Audit Log — giai đoạn 13

Audit theo dõi những thao tác nghiệp vụ và bảo mật được chọn, phục vụ truy vết cho Admin. Không phải kho chứa toàn bộ HTTP request, nội dung khám bệnh hoặc tin nhắn.

## Phạm vi và dữ liệu

Dùng bảng AuditLogs hiện có, không migration, bảng, cột, index hoặc enum mới. Có 16 trường: Id bigint; UserId nullable; Action; EntityName nullable; EntityId nullable; OldValues/NewValues JSON nullable; IpAddress; UserAgent; RequestPath; HttpMethod; StatusCode nullable; IsSuccess; CorrelationId; CreatedAt UTC. EntityName thực tế nullable khác bảng dự kiến của prompt nhưng được giữ nguyên, writer mới luôn đặt tên hợp lệ.

Repository kế thừa AppendRepository/IAddRepository, không cung cấp Update/Remove. API chỉ có hai GET dành cho Admin. Interceptor từ chối entity AuditLog Modified/Deleted ngay cả khi audit capture tắt. Điều này không ngăn DBA, raw SQL hoặc implementation cố tình bỏ interceptor sửa database.

## Thành phần và DI

- AuditRequestContext/IAuditContextAccessor: metadata trung lập, không HttpContext trong Application.
- AuditLogContextProvider ở API: actor từ principal đã xác thực, IP trực tiếp Connection, route không query, correlation từ server.
- AuditFieldPolicy/AuditDataSanitizer: allowlist riêng theo entity, names-only cho trường cá nhân/nhận xét, giới hạn và kiểm tra lại JSON lịch sử.
- AuditEventBuffer scoped: event chờ và semantic description của entity, không phụ thuộc DbContext/repository.
- AuditEntryCollector scoped theo DbContext: phát hiện thay đổi được chọn, chờ ID/khóa ngoại thật.
- AuditSaveChangesInterceptor scoped: capture trước save, complete sau save; không gọi SaveChanges đệ quy.
- AuditLogWriter scoped: chuẩn hóa event, tạo AuditLog và Add qua repository; không commit.
- UnitOfWork scoped: sở hữu transaction và hai đợt save nghiệp vụ/audit.
- AuditFailureStore scoped: context/tracker độc lập, chỉ ghi audit thất bại sau khi transaction cũ đã kết thúc.
- AuditLogService scoped: quyền Admin hiện hành, validate query, mapping/sanitization.
- Sanitizer/options/TimeProvider stateless hoặc singleton; SecurityGate singleton thread-safe và bounded.

Buffer tách writer giúp tránh vòng DbContext -> interceptor -> writer -> repository -> DbContext. GetRequiredService chỉ có tại composition callbacks, không service locator trong nghiệp vụ. Infrastructure dùng TryAdd fallback context hệ thống/TimeProvider để DI persistence độc lập vẫn resolve được; API cung cấp request accessor thật.

## Quyền đọc

Controller dùng AdminOnly; JWT/session validator hiện có xác nhận account và role ở database. Service tiếp tục UserManagementGuard.AdminAsync trước query. Guest/Patient/Doctor không được đọc; account inactive/deleted/locked hoặc session revoked không được tiếp tục qua authentication hiện có. Không thêm Auditor/SuperAdmin.

Actor là người thực hiện, không phải UserId của tài nguyên bị sửa. Đăng nhập/refresh thành công có actor đã xác thực đáng tin trong service. Login/refresh thất bại anonymous không ghi email nhập. UserId null hiển thị “Chưa xác thực / không xác định” khi có HTTP, hoặc “Hệ thống / không xác định” khi không có HTTP; không mặc định mọi null đều là hệ thống.

Tên actor truy vấn là tên hiện tại, không phải snapshot lịch sử. User đã soft delete vẫn giữ log và hiện “Người dùng đã xóa #ID”; không có global filter làm mất log.

## Phân công sự kiện

Entity collector theo dõi User, UserRole, Doctor, Patient, Specialty, DoctorSpecialty, DoctorSchedule, TimeSlot, Appointment, Review, Notification và Conversation. Không Message, RefreshToken snapshot, PasswordResetToken, ConversationMember read/mute/typing, AuditLog hoặc AppointmentStatusHistory. Các loại chưa allowlist mặc định không capture.

Created/Updated/Deleted, SoftDeleted/Restored, Activated/Deactivated có action chung. UserRole dùng RoleAssigned/RoleRemoved. Appointment dùng Created/StatusChanged/Cancelled/Rescheduled. Admin Review service Describe để chọn Approved/Rejected/Hidden/Published thay vì thêm một event trùng với collector. DoctorReply/Comment chỉ ghi tên trường đã đổi.

Tạo schedule kèm slot tổng hợp SlotCount trên log schedule, không tạo hàng chục log lặp; block/unblock slot có log theo ID slot. Notification chỉ capture tạo notification nghiệp vụ không phải NewMessage, không read/read-all/dispatch/email retry/polling. Chat chỉ capture Conversation mới/metadata trạng thái, không từng Message, file, presence hay receipt.

Auth services Stage sự kiện LoginSucceeded, RefreshSucceeded, Logout/LogoutAll, SessionRevoked, PasswordResetRequested/Completed, PasswordChanged và token replay. Register Describe User để không trùng Registered và Created. Account lockout có semantic description trên thay đổi LockoutEnd.

Middleware ghi các failure được chọn: login/refresh401, Admin API401/403, tài nguyên Chat/Appointment403/404 với principal xác thực, mutation quản trị/lịch hẹn409. 404 riêng tư được ghi là sự kiện truy cập không thành công; không khẳng định mọi404 là hành vi tấn công. Không ghi mọi400/401/403/404 toàn hệ thống.

## Structured logging

Dùng ILogger hiện có và logging scope CorrelationId, không thêm Serilog/package/file sink. Technical log chỉ loại lỗi, correlation và số flood suppression; không exception.ToString, SQL parameter, body hay nội dung audit. Console không phải kho audit bền vững. Không worker/outbox/notification/email khi có audit.

AuditOptions mặc định Enabled=true, Authentication/Security=true, IncludeIp/UserAgent=true, page20/max100, snapshot16384bytes. Tắt audit là cấu hình rõ ràng, startup cảnh báo; các lượt host smoke dùng biến môi trường Audit__Enabled=false riêng tiến trình, không sửa mặc định.

Xem [Interceptor/transaction](AuditInterceptorDesign.md), [bảo mật](AuditSecurityDesign.md), [API](AuditLogAPI.md), [frontend](FrontendAuditLogManagement.md) và [báo cáo A–Q](Phase13Report.md).
