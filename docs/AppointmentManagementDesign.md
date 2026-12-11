# Thiết kế Appointment Management — giai đoạn 9

## Audit và phạm vi

Đã đối chiếu source, configurations, enums, snapshot, migration và metadata chỉ đọc BookingCareDB:19 bảng nghiệp vụ,8 migration, AppointmentCode unique, TimeSlotId filtered unique cho Status0/1/2/5, RescheduledFromId filtered unique khi khác null, RowVersion timestamp và FK đến TimeSlot/DoctorSpecialties. Source history có old/new status checks, FK NoAction, ChangedAt và append-only repository. Không thiếu ràng buộc cốt lõi nên không đổi schema.

Triển khai54 chức năng:
| Mã | Phần triển khai |
|---|---|
| APT01–09 | Public chọn Doctor/Specialty/date/slot, Patient profile, reason, review, create Pending, code/success |
| APT10–20 | Patient list/detail/upcoming/history/cancel/reschedule/status/history/filter/page |
| APT21–32 | Doctor list/today/upcoming/detail/minimal Patient/reason/confirm/reject/cancel/complete/no-show |
| APT33–37 | Doctor keyword/status/date/history/sort/page trong lịch sở hữu |
| APT38–46 | Admin all/list/detail/code/name/doctor/specialty/status/date/fee filters |
| APT47–54 | Admin confirm/reject/cancel/reschedule/complete/no-show/history/sort/page |

Bảng trên là phạm vi mã nguồn, không khẳng định54 luồng đã chạy ghi trên SQL.

## Thành phần và trách nhiệm

AppointmentService điều phối use case; AppointmentBookingValidator kiểm tra điều kiện trong transaction; AppointmentStatusTransitionPolicy thuần kiểm tra7 transition; AppointmentCodeGenerator dùng RandomNumberGenerator. AppointmentAccess chia sẻ scope/ownership, khóa và transaction; AppointmentMappings chuyển snapshot sang DTO theo actor và tính cờ UI.

Mở rộng AppointmentRepository/AppointmentStatusHistoryRepository/PatientRepository hiện có. Snapshot projection chỉ chọn scalar cần thiết, không lấy User Entity/hash/token cho Appointment DTO. Workflow đọc Appointment+TimeSlot+Schedule; history chỉ thêm và truy vấn. Repository không SaveChanges/IQueryable contract. ISchedule/TimeSlot services và occupancy predicate vẫn được tái sử dụng; không viết lại module cũ.

AppointmentOptions bind/validate startup: PatientCancellationDeadlineHours2, PatientRescheduleDeadlineHours2, CodePrefixBC; prefix1..12 chữ hoa/số, deadline0..168giờ. Cả hai dùng ScheduleOptions.ClinicTimeZone qua ScheduleClock, cùng horizon mặc định90ngày. Không cấu hình timezone/horizon thứ hai.

## Booking validation

Current endpoint Patient cần role/current User hợp lệ, resolve PatientId từ identity. BookingPatient projection kiểm tra profile active, User active/chưa deleted/có rolePatient. Bắt buộc họ tên không rỗng<=100, phone9..15 chữ số có thể bắt đầu+, DOB không tương lai và Gender thuộc enum (0 hợp lệ). Không yêu cầu Address/Avatar/completion100%/email verification.

Doctor dùng PublicEligible từ giai đoạn7, User lockout tạm thời không trở thành điều kiện ẩn chuyên môn. Selected specialty có thể là phụ, phải active/chưa deleted và link DoctorSpecialty active. Slot phải thuộc schedule của đúng Doctor, scheduleactive, notblocked,30phút đúng mốc/phút/giây, trong horizon và chưa bắt đầu.

Occupying dùng ScheduleRules chung: Pending/Confirmed/Completed/NoShow. Kiểm tra slot có đối thủ và Patient overlap cùng WorkDate theo StartA<EndB && StartB<EndA. Hai slot liền nhau không giao nhau. Confirm/reschedule loại trừ chính Appointment cũ khỏi các truy vấn cạnh tranh.

Expected fee chỉ để so sánh với Doctor hiện tại; luôn lưu fee từ Doctor. Giá0 hợp lệ nhưng phải có trường xác nhận trong JSON. Giá đổi trả409+giá mới, không tạo lịch hoặc tự retry.

## State machine và thời gian

Pending→Confirmed/Rejected/Cancelled.
Confirmed→Completed/Cancelled/NoShow/Rescheduled.
Mọi trạng thái khác kết thúc, không mở lại. Không API cập nhật status tùy ý.

Confirm cần chưa bắt đầu và tài nguyên/profile còn đủ điều kiện, không đổi fee snapshot. Reject chỉ Pending, reason<=500, có thể xử lý quá giờ, lưu lý do trong history chứ không CancelledAt/CancellationReason.

Patient cancel Pending/Confirmed trước Start ít nhất deadline (mặc định2giờ, đúng mốc được phép), luôn phải chưa bắt đầu. Doctor/Admin có thể cancel Pending quá giờ để xử lý tồn đọng; Confirmed chỉ hủy trước Start. CancellationReason<=500, CancelledAt UTC. Không tự mởblock hoặc xóa bản ghi.

Reschedule chỉ Confirmed; Patient đủ deadline, Admin trước Start, Doctor không có quyền đổi. Target cùng Doctor, giữ Patient/Specialty, khác slot cũ, revalidate profile/slot/overlap/fee. Old giữ code/slot/fee/reason/audit cũ, đổi statusRescheduled; New có code mới, fee hiện hành, Pending, RescheduledFromId, reason khám sao chép; lý do đổi nằm ở history cũ. Một transaction cho cả hai lịch và hai history, không commit giữa chừng. Target khác slot nên không cần giải phóng cùng unique key để insert; unique RescheduledFromId bảo vệ một replacement trực tiếp.

Complete/NoShow chỉ Confirmed khi now>=End UTC. CompletedAt chỉ cho Complete; NoShow có ChangedAt trong history, không thêm cột. Không background job, auto-expiry, notification hay payment.

## History và privacy

Mỗi create/transition thực sự có history trong cùng transaction. Không history cho request bị từ chối trước mutation; lỗi lưu phải rollback. OldStatus lấy từ entity đã đọc, actor lấy current UserId, ChangedAt UTC từ TimeProvider. History append-only, phân trang ChangedAt+Id. Không ghi reason khám vào history đầu tiên nếu không cần thiết.

Patient chỉ lịch sở hữu, Doctor chỉ lịch DoctorId resolve từ identity; Admin vẫn theo state machine. Các API cùng dùng service nhưng actor cố định từ controller, không union quyền của User nhiều role. Có thể xem lịch sử liên quan hồ sơ đã inactive/deleted vì không global filters; tài khoản đang gọi vẫn phải được Auth cho phép. Admin có thể resolve Pending tồn đọng mà không bị áp điều kiện tạo lịch mới một cách máy móc.

Patient response không có patient object. Doctor/Admin nhận Patient name và detail phone/DOB/gender cần thiết, không address/emergency/email/token. AppointmentCode không là bằng chứng xác thực. Tên/ảnh hiện tại, chỉ fee là snapshot. NoStore response; reason/health data không URL/localStorage/sessionStorage/log.

## Transaction và concurrency

Thứ tự khóa transaction-scoped:
Administration→Doctor→Patient→primarySpecialty+selectedSpecialty tăng dần→old/newSchedule tăng dần→Appointment nếu có→actor/PatientUser/DoctorUser tăng dần.

Administration là khóa chung giai đoạn5–8; Patient lock bảo vệ overlap, Doctor/Specialty/Schedule phối hợp eligibility và block/delete/deactivate. Schedule lock bao phủ mọi slot, không thêm slot-lock table. Các writer subset không được đảo thứ tự. Tất cả kiểm tra trọng yếu được đọc lại sau khóa, không dùng preflight làm quyết định cuối.

Mỗi mutation dùng một UoW/DbContext/transaction, Save/Commit một lần. Touch UpdatedAt parent schedule để RowVersion/count collection đổi khi occupancy thay đổi. Không đặt IsBlocked để mô phỏng booking.

Client RowVersion Base64 8byte được so với bản vừa đọc và đặt EF OriginalValue. SQL concurrency, đúng unique index hoặc FK được map lỗi an toàn qua abstraction Infrastructure. Rollback dùng CancellationToken.None, giữ lỗi gốc nếu cleanup cũng lỗi; UoW hiện có invalidate failed scope. Không retry Save/commit hoặc lỗi kết quả commit chưa rõ.

CodeGenerator sinh prefix-date-8ký tự crypto, không MaxId/count hoặc PII. Thử tối đa5 candidate đã tồn tại trước Add. UniqueCode race thật trả409 riêng; không retry SQL trong scope lỗi, không kết luận mã không bao giờ trùng. Unique slot và rescheduled source được phân biệt, không gọi mọi DbUpdateException là hết chỗ.

Các khóa và index là cơ chế triển khai. Fake/tracker/metadata không chứng minh concurrent request, deadlock, rollback và filtered unique đã được kiểm chứng thực tế. Writer SQL ngoài quy ước không được bảo đảm bởi applock. Xem Phase9Report cho danh sách Not Verified.
