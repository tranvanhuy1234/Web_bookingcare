# Quy tắc nghiệp vụ và ranh giới giai đoạn 2

## Database đã bảo đảm

- Email chuẩn hóa, tên Role, token hash, tên/slug chuyên khoa và mã lịch hẹn duy nhất.
- Một User có tối đa một hồ sơ Doctor và một hồ sơ Patient; UserRole và các bảng trung gian không trùng composite key.
- LicenseNumber duy nhất khi khác null; một bác sĩ có tối đa một chuyên khoa chính đang hoạt động.
- Kinh nghiệm, giá khám, retry count và kích thước tệp không âm; enum nằm trong miền cho phép.
- Token hết hạn sau CreatedAt; metadata hỗ trợ rotation, thu hồi và token dùng một lần. Giai đoạn4 đã triển khai vòng đời token trong Auth service; xem AuthenticationDesign.md.
- Không trùng ngày làm việc bác sĩ; không trùng giờ bắt đầu trong cùng lịch.
- TimeSlot dài đúng 30 phút, bắt đầu phút 00/30 và giây 0, EndTime lớn hơn StartTime, không qua ngày. SQL time(0) có độ chính xác giây; Application phải từ chối giá trị có phần giây thập phân trước khi provider làm tròn.
- Chỉ một Appointment có Status 0/1/2/5 chiếm TimeSlot. Cancelled=3, Rejected=4, Rescheduled=6 giải phóng chỗ; Completed/NoShow vẫn giữ chỗ.
- DoctorId/SpecialtyId của lịch hẹn phải tồn tại trong DoctorSpecialties; chưa bảo đảm quan hệ đó đang hoạt động.
- Một lịch cũ có tối đa một lịch thay thế trực tiếp; một Review cho mỗi Appointment kể cả khi Review đã xóa mềm.
- Rating 1–5, moderation status hợp lệ; một Conversation loại Appointment cho mỗi lịch hẹn và loại này bắt buộc có AppointmentId.
- Sender phải có bản ghi thành viên của cùng Conversation. FK không kiểm tra LeftAt; thành viên đã rời phòng phải được Application từ chối gửi.
- ReplyToMessageId và LastReadMessageId thuộc cùng Conversation bằng composite FK.
- Message Text cần Content không rỗng/khoảng trắng thông thường. Image/File cần URL, tên, kích thước và MIME type; đây chưa phải kiểm tra tệp an toàn.
- JoinedAt/LeftAt hợp lệ; ClientMessageId duy nhất theo người gửi.
- Audit OldValues/NewValues là JSON hợp lệ nếu có giá trị.
- NoAction chặn xóa principal khi còn dependent; không tự xóa dây chuyền.

## Application Service cần kiểm tra ở các giai đoạn sau

### Tài khoản, token và bảo mật

Giai đoạn4 đã triển khai chuẩn hóa email, validation auth, PasswordHasher, JWT, rotation/revoke/reset-token consume nguyên tử, role/policy và ownership sessions. Không lưu secret, mật khẩu gốc hoặc token gốc. Quyền sở hữu tài nguyên Appointment/Chat/Review và user-management CRUD vẫn chờ giai đoạn tương ứng.

### Lịch khám và lịch hẹn

- TimeSlot phải thuộc đúng Doctor của Appointment.
- DoctorSpecialty phải đang hoạt động khi đặt.
- Bệnh nhân không được đặt hai bác sĩ vào các khung giờ chồng lấn.
- Không đặt quá khứ, khung giờ bị khóa hoặc với bác sĩ/chuyên khoa ngừng hoạt động.
- Kiểm tra tài khoản/hồ sơ bệnh nhân hoạt động và quyền đặt/hủy/đổi lịch.
- Giá khám trong Appointment là giá tại thời điểm đặt; không cập nhật theo giá Doctor về sau.
- Quy tắc chuyển trạng thái hợp lệ và các mốc ConfirmedAt/CancelledAt/CompletedAt cần service.
- Không xóa vật lý lịch hẹn; không dùng soft delete cho Appointment.

### Đánh giá

Chỉ bệnh nhân sở hữu lịch Completed được đánh giá. Chỉ bác sĩ liên quan được trả lời. Admin có quyền kiểm duyệt. Điểm trung bình chỉ tính Review Published, chưa bị xóa; không lưu sẵn RatingAverage/TotalReviews trong Doctor. Khi khôi phục/sửa Review đã xóa mềm, sử dụng lại bản ghi phù hợp, không tạo trùng AppointmentId.

### Thông báo

ReferenceType/ReferenceId là tham chiếu linh hoạt, không có FK giả. Application phải kiểm tra đối tượng, quyền sở hữu và loại tham chiếu. Tạo thông báo, chống lặp, lịch phát hành và gửi lại email chưa có service/background job.

### Chat

Phiên bản nghiệp vụ đầu tiên chỉ dành cho bác sĩ–bệnh nhân liên quan đến lịch hẹn. Kiểm tra quyền tham gia, thành viên còn hoạt động, nội dung, hạn chế tệp, MIME thực tế, quyền tải tệp và giới hạn kích thước. Giai đoạn12 đã bổ sung SignalR, private storage và presence; Group Chat vẫn ngoài phạm vi. EditedAt và LastMessageAt do Application quản lý. Xem mục Chat giai đoạn12 bên dưới.

### Audit và lịch sử

AppointmentStatusHistories và AuditLogs được thiết kế append-only; không có API cập nhật/xóa. Quyền database và chính sách write ở Application cần hạn chế sửa/xóa khi triển khai nghiệp vụ. NoAction không thay thế kiểm soát quyền ghi trực tiếp. Không ghi PasswordHash, TokenHash, secret, Authorization header, lý do khám hoặc tin nhắn riêng tư vào audit JSON. Giai đoạn 2 chưa có audit middleware.

## Transaction bắt buộc trong tương lai

- Đổi lịch: cập nhật lịch cũ và tạo lịch mới trong cùng transaction.
- Đổi trạng thái và ghi AppointmentStatusHistory trong cùng transaction.
- Rotation refresh token, thu hồi token cũ và tạo token mới phải nguyên tử — đã triển khai ở giai đoạn4 dưới SQL user lock.
- Tiêu thụ password reset token phải một lần — giai đoạn4 dùng user lock + transaction và revoke các token/phiên liên quan.
- Tạo các bản ghi nghiệp vụ liên quan cần transaction phù hợp; chưa triển khai Unit of Work.

## Concurrency control

RowVersion trên DoctorSchedules, TimeSlots, Appointments giúp phát hiện stale update. Nó không chặn hai insert khác nhau và không tự giải quyết toàn bộ race condition.

Filtered unique index trên TimeSlotId là hàng rào cuối cùng cho hai insert chiếm cùng slot. Service phải dùng transaction, xử lý unique violation/DbUpdateConcurrencyException phù hợp và kiểm tra trạng thái trong cùng chiến lược đồng thời. Kiểm tra tồn tại rồi insert riêng rẽ không đủ.

Kiểm tra bệnh nhân trùng giờ ở các bác sĩ khác nhau không được index hiện tại bảo đảm; cần chọn cơ chế khóa/isolation/điều phối đúng trong giai đoạn Appointment Management. Interceptor timestamp và test dữ liệu không phải booking service.

## Soft delete và lịch sử

Users, Doctors, Specialties, Reviews, Messages có IsDeleted/DeletedAt. Không dùng global query filter để bảo toàn truy vấn lịch sử qua required navigation. Repository giai đoạn 3 phải tách truy vấn hoạt động và lịch sử một cách tường minh, giữ kiểm soát truy cập. Không tự chuyển mọi lệnh Delete sang soft delete.


## Bổ sung giai đoạn 5 — quản lý tài khoản và vai trò

- Profile chỉ sửa FullName/PhoneNumber/avatar; Email và trạng thái bảo mật dùng nghiệp vụ riêng, không mass assignment.
- Xóa mềm giữ Email duy nhất, Role, hồ sơ và lịch sử; không phải xóa dữ liệu cá nhân hoàn toàn.
- Deactivate/delete cấm tự làm, cấm làm mất Admin cuối đủ điều kiện, chặn lịch Pending/Confirmed ở cả Doctor/Patient.
- Restore về inactive; activate không đổi IsEmailVerified/unlock/khôi phục token; unlock không activate/đổi IsEmailVerified.
- Gán Role cần quan hệ chưa tồn tại, Doctor active/chưa xóa hoặc Patient active tương ứng; không tạo hồ sơ ở giai đoạn5.
- Thu hồi phải giữ ít nhất một Role, cấm tự thu hồi Admin, bảo vệ Admin cuối, kiểm tra lịch tương ứng Doctor/Patient.
- Role/state và revocation dùng cùng transaction, global admin lock → account locks tăng dần, kiểm tra lại actor sau đợi.
- Tên/phone/avatar không bắt buộc thu hồi phiên. Role/deactivate/delete thu hồi mọi phiên. Delete/deactivate còn revoke reset token.
- Giai đoạn9 phải phối hợp cùng khóa account khi tạo lịch để không đặt lịch đồng thời với deactivate; chưa có Appointment Service ở đây.
- Chi tiết thiết kế và giới hạn: UserManagementDesign.md, UserManagementAPI.md, FileStorageDesign.md.

## Authentication không bắt buộc xác minh Email

Register tạo User/UserRole Patient/Patient atomic, giữ IsEmailVerified=false, không gửi Email, không auto-login. Frontend chuyển Login, tài khoản chưa xác minh vẫn login/refresh/access khi active/chưa deleted/chưa lockout và phiên hợp lệ. Admin cuối cùng được tính không phụ thuộc IsEmailVerified; giữ global lock/transaction. Chỉ bốn trạng thái Deleted/Inactive/Locked/Active; không filter verification. Không sửa dữ liệu cũ/schema. Password Recovery vẫn cần token Email dùng một lần; Email chưa xác minh không chứng minh quyền sở hữu hoặc danh tính. Các quy tắc mật khẩu/session/role còn nguyên.

## Chuyên khoa — giai đoạn6

Name và Slug duy nhất, kể cả đã soft-delete. Name<=100, Description plaintext<=2000; Slug<=150 do server sinh từ tiếng Việt, hậu tố số khi trùng; không đổi Slug khi sửa Name. Không có hierarchy/featured/order hoặc DoctorCount column.

Public chỉ active/chưa xóa, kể cả0 bác sĩ. Public DoctorCount/Admin ActiveDoctorCount đếm distinct DoctorId với link active, Doctor active/chưa xóa, User active/chưa xóa và Role Doctor; không yêu cầu verified hoặc loại vì temporary lockout. Admin DoctorCount gồm toàn bộ liên kết; không phải số lịch trống.

Deactivate/delete chặn bác sĩ đủ điều kiện hoặc lịch Pending/Confirmed. Không tự sửa Doctor/User/link/Appointment. Soft-delete giữ history/ImageUrl/file; restore inactive, activate riêng. Không sửa/thay ảnh trên deleted record.

Name/Slug decision lấy catalog lock; state/image/update cùng Specialty lock để đọc lại và thay đổi nhất quán. Giai đoạn7/9 phải dùng cùng Specialty lock khi ghi quan hệ/lịch và recheck eligibility; không tuyên bố đã khóa được writer tương lai chưa tồn tại. Chi tiết tại SpecialtyManagementDesign.md.


## Quy tắc bổ sung giai đoạn 7

Một User có thể có cả Doctor và Patient; tạo profile từ User bảo toàn mật khẩu/role/profile còn lại. Thêm role thu hồi phiên trong transaction. Doctor chỉ tự sửa Biography; Patient chỉ tự sửa DateOfBirth/Gender/Address. Restore Doctor về inactive; không xóa Patient. Thay trạng thái hoặc thu hồi chuyên khoa phải kiểm tra lịch liên quan, giữ lịch sử và không tự hủy lịch. Tuổi và completion tính từ dữ liệu hiện tại, không thêm cột. Xem [thiết kế](DoctorPatientManagementDesign.md).


## Schedule — giai đoạn 8

TimeSlot cố định30phút, không mốc lẻ/giây/phần giây hoặc qua đêm; mặc định06:00–22:00, clinic timezoneAsia/Ho_Chi_Minh. Ngày tạo hôm nay..90ngày tới, slot bắt đầu đúng thời điểm hiện tại đã hết hạn. Nhiều ca không sinh slot trong giờ nghỉ. Batch tối đa31ngày inclusive, không bỏ ngày trùng; một request một transaction.

Note<=500, ngày/Doctor bất biến. Add cần lịch active, Doctor hợp lệ, không overlap; đổi collection phải update parentversion. BlockReason bắt buộc<=255; block/unblock cần future/active/notoccupied/version. Batch kiểm tra tất cả trước sửa. Pending/Confirmed/Completed/NoShow chiếm chỗ; Cancelled/Rejected/Rescheduled không chiếm chỗ nhưng giữ lịch sử chặn delete. Delete chỉ slot chưa từng có Appointment, giữ parent và các dữ liệu liên quan.

Deactivate chặn Pending/Confirmed, không hủy lịch hẹn hoặc đổi slotblock. Activate cần Doctor hợp lệ/ngày phù hợp/ít nhất một slotfuture, không tự mởblock. Public dùng eligibility Doctor giai đoạn7 +scheduleactive+future+notblocked+notoccupied, không lộ ghi chú/lý do/version/bệnh nhân. Status ưu tiên Booked→Expired→Blocked→Unavailable→Available, số đếm có thể chồng lấn. Chỉ xem availability, không đặt lịch.


## Appointment — giai đoạn 9

Patient booking cần User/profile active/rolePatient, name/phone/DOB/Gender hợp lệ; Gender0 không là missing. Không yêu cầu address/avatar/completion100%/email verification. Doctor và selected specialty/link phải hợp lệ; có thể chọn specialty phụ. Slot đúng Doctor, active/future/notblocked/30phút, trong horizon Schedule. Chặn occupied và Patient overlap theo thời gian, không chỉ TimeSlotId.

Fee chính thức lấy Doctor và lưu snapshot, expected fee JSON bắt buộc kể cả0. Giá thay đổi409+giá mới, cần xác nhận lại. Code crypto theo ngày khám, không là credential.

Pending→Confirmed/Rejected/Cancelled; Confirmed→Completed/Cancelled/NoShow/Rescheduled; các trạng thái khác kết thúc. Patient cancel/reschedule cần trước Start ít nhất deadline mặc định2giờ, đúng mốc được phép. Admin/Doctor có thể xử lý Pending tồn đọng; không cancel Confirmed đã bắt đầu. Complete/NoShow chỉ sau EndTime. Reject reason vào history, không CancellationReason.

Reschedule chỉ Patient/Admin, giữ Doctor/Patient/Specialty, target khác slot, oldRescheduled/newPending cùng transaction và hai history, không sửa slot/fee/code/reason cũ. Mọi create/transition có append-only history. Occupancy dùng rule Schedule chung, không thay IsBlocked hoặc tự background-transition. Không payment/notification/medical records.
## Thông báo — giai đoạn10

Thông báo thuộc User hiện tại, kể cả Admin không đọc hộ. Chỉ published và due mới list/detail/count/read. ReadAt đầu giữ nguyên; readAll conditional SQL, không tải lịch sử toàn bộ. ID bigint xuất chuỗi.

Ma trận người nhận ở NotificationManagementDesign.md: Created hai bên; Doctor confirm/reject/cancel chỉ Patient; Admin confirm/reject/cancel và Patient cancel hai bên; Reschedule hai bên trên lịch mới, không Created phụ; Complete/NoShow/Reminder chỉ Patient. User nhiều role dedup một recipient; NoShow enum System/reference riêng.

Confirmed mới lên24h/2h chưa qua; invalidate khi status đổi/đã bắt đầu. Catch-up chỉ sibling due mới nhất, gồm sibling đã published. Không xóa lịch sử. Notifications lưu cùng transaction appointment, publication/gửi mạng sau commit. Email opt-in và allow-list; retry chỉ transient, initial+3retry, không exactly-once. Quy tắc chi tiết ở EmailNotificationDesign.md.
## Review & Rating — giai đoạn11

Chỉ Patient role/profile hoạt động đánh giá Completed của mình; không áp eligibility booking mới cho lịch sử. Rating nguyên1–5, comment optional2000. Một Appointment một Review kể cả deleted; create Pending, restore reuseID/CreatedAt. Changed edit Pending/Published/Rejected->Pending/resetdecision/reply; noop giữ nguyên; Hidden không edit thường. Delete mềm; restore Hidden giữ Hidden/quyết định, cần Admin publish hiện tại.

Admin approve Pending, reject Pending(reason500), hide Published(reason), publish Hidden. Không review deleted, không sửa điểm/comment/reply của Patient/Doctor, không tự kiểm duyệt authored/received review dù nhiều role. Doctor chỉ một reply Published/own; POSTkhôngoverwrite, edit/delete cần tồn tại+version. Reply PHI/fair moderation là trách nhiệm người dùng/kiểm duyệt, không máy tự phát hiện toàn bộ.

Public chỉ Doctorpubliceligible + ReviewPublished/!deleted/Completed, ẩn danhBackend, rating avg/count/distribution từ cùng tập. Không lưu rating summary hoặc tính theo trang. Review không thay status/fee/slot. Notification review generic, NotRequiredemail; DoctorNewReview lần đầu, Patient mỗi moderation/replyCreate; khóaevent version không gộp các lần duyệt hợp lệ. Xem ReviewManagementDesign.md/API cho transaction/version/limits.

## Chat — quy tắc đã triển khai giai đoạn 12

Chỉ hai tài khoản khác nhau Patient/Doctor của Appointment, đúng role/profile hiện tại và membership không LeftAt. Admin không có quyền mặc định. Pending/Confirmed/Completed cho tạo/gửi/sửa/thu hồi/typing nếu cả hai đủ điều kiện; trạng thái đóng hoặc conversation inactive cho history/read/archive/mute. Profile inactive có thể xem lịch sử nếu tài khoản/role/ownership còn hợp lệ, không ghi/realtime.

GUID sender+clientMessageId unique, retry không tạo tin/notice lần hai, sau edit/delete trả trạng thái hiện tại hoặc conflict. Text<=4000, reply cùng conversation chưa deleted; sửa text/thu hồi own message trong15phút với hash ExpectedVersion. Tombstone che content/file/quote qua API. LastMessageAt chỉ đổi khi tin mới; read monotonic, unread loại own/deleted nhưng vẫn tính archived/muted.

Archive/mute chỉ member hiện tại, idempotent; tin mới bỏ archive người nhận. Mute giữ live chat/unread, không notice mới hoặc backfill. NewMessage7 generic reference Conversation/emailNotRequired trong cùng transaction, không PHI payload.

PDF bị từ chối; ảnh5MB decode+reencode, TXT/DOCX/XLSX10MB hạn chế cấu trúc; storage private/authorized streaming. Presence một instance, nhiều tab/session hiện hành, typing có timeout; trạng thái kết nối không có nghĩa sẵn sàng khám. Xem sáu thiết kế Chat và báo cáo Phase12Report.md cho giới hạn/kiểm chứng.


## Audit Log — giai đoạn 13

Chỉ Admin hiện hành đọc list/detail; không API tạo/sửa/xóa/export. Actor là người thực hiện, EntityId là tài nguyên bị thay đổi. Snapshot chỉ field allowlist, dữ liệu cá nhân/Review chỉ tên trường đổi; không password/token/medicalreason/Chat/filepath.

Success audit cùng transaction nghiệp vụ, audit bắt buộc lỗi thì rollback. Business IsSuccess không giả HTTP200, StatusCode có thể null; không sửa log sau response. Failure được chọn ghi sau rollback qua tracker độc lập, lỗi ghi không biến kết quả auth thành thành công.

Không audit mọi request/GET/poll/typing/receipt/message hoặc notification read/dispatch/retry. Correlation chung nhiều log không phải unique dedup. Không thay AppointmentStatusHistories, role/LastAdmin/Chat rules; không tự retention/xóa audit. Snapshot lịch sử được kiểm tra lại khi đọc. Xem AuditLogManagementDesign.md và AuditSecurityDesign.md.


## Dashboard — giai đoạn 14

Period statistics dùng ngày khám WorkDate inclusive, default30ngày/max366; không CreatedAt. Mọi7status là current state; Rescheduled và replacement là các Appointment records riêng. CompletionRate=Completed/Total, không là tỷ lệ chất lượng hoặc chỉ các lịch đã kết thúc.

Doctor/Patient chỉ scope profile của mình; current account/role hợp lệ, profile inactive giữ quyền đọc lịch sử, Doctor deleted/missing profile bị chặn. Admin counts là hiện tại, không theo date filter. Today mọi trạng thái và upcomingPending/Confirmed chưa bắt đầu top5 độc lập period. Không payment/revenue giả. Công thức/giới hạn xem DashboardStatisticsDesign.md.
