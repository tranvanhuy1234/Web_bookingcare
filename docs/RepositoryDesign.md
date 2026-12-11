# Repository Pattern — BookingCare giai đoạn 3

## Mục đích và ranh giới

Repository tập trung LINQ/EF, projection an toàn và các hợp đồng truy cập theo use case. Application định nghĩa interface, Infrastructure triển khai. DbContext vốn có nhiều chức năng repository/UoW; abstraction dự án giúp service tương lai dùng hợp đồng rõ ràng, không cố che mọi API EF.

Không có service/controller nghiệp vụ mới. Repository không phân quyền, tạo JWT, đặt/hủy/đổi lịch, gửi email hay phát realtime.

## Generic và hợp đồng khả năng

IReadRepository<TEntity,TKey> hỗ trợ GetByIdAsync, GetAllAsync, FindAsync, FirstOrDefaultAsync, AnyAsync, CountAsync và GetPagedAsync. TEntity kế thừa BaseEntity<TKey>, TKey struct/IEquatable<TKey>, hiện có int/long. Không dynamic/reflection tìm key. Điều kiện là Expression<Func<TEntity,bool>>, không Compile/AsEnumerable.

IAddRepository: AddAsync/AddRangeAsync. IUpdateRepository: Update/UpdateRange. IWriteRepository kết hợp Add/Update với Remove/RemoveRange. IRepository kết hợp generic read/write.

ReadRepository truy vấn dữ liệu; EntityRepository tái sử dụng read/add/update không có Remove. Repository bổ sung CRUD vật lý nhưng **không đăng ký open generic CRUD trong DI**. Các entity hiện tại cần bảo toàn lịch sử nên không có entity nào được mở generic CRUD production. Generic read chỉ đăng ký đóng IReadRepository<Role,int>, danh mục nhỏ không chứa dữ liệu nhạy cảm.

Specific interface editable có GetByIdAsync và Add/Update, không kế thừa GetAll hoặc CRUD đầy đủ. AppendRepository chỉ Add/Range; AuditLog/AppointmentStatusHistory không có Update/Remove cả trên interface và implementation. Role/Statistics chỉ đọc. Không có Remove vật lý cho Appointment hoặc entity cần giữ lịch sử.

## Tracking và ghi dữ liệu

Mặc định AsNoTracking. Truy vấn cập nhật phải chọn tracking: true, sửa scalar rồi gọi IUnitOfWork.SaveChangesAsync; không cần Update máy móc.

AddAsync/AddRangeAsync chỉ stage thay đổi, không ghi SQL hoặc commit. Add có hành vi theo dõi graph mới của EF; caller chọn graph hợp lệ. Repository không mở transaction, không SaveChanges, không dispose DbContext.

Update không dùng DbSet.Update/UpdateRange trên graph. Entity tracked có thể DetectChanges; detached **bắt buộc chỉ rõ scalar expression** như Update(user, x => x.FullName). Attach root ở Unchanged, đánh dấu các property chỉ định. Không chọn key, CreatedAt hoặc concurrency token; giữ RowVersion gốc để phát hiện stale update. Caller vẫn cần bảo vệ quyền sửa và whitelist field. Test SQL xác nhận detached navigation không bị ghi đè.

## Pagination

PaginationParams bất biến: page 1, size 10, tối đa 100; tham số sai/offset vượt int.MaxValue bị từ chối bằng ArgumentOutOfRangeException. PagedResult trả Items rỗng thay null; TotalPages=0 khi tập rỗng. Trang vượt phạm vi giữ TotalCount nhưng Items rỗng.

Sort có whitelist và Id làm tie-breaker. CountAsync và Skip/Take ở SQL Server. Count/Items là hai query riêng, không hứa snapshot nhất quán khi ghi đồng thời. Overload projection của QueryPaging sort/page entity trước Select read model, tránh lỗi EF dịch OrderBy trên record constructor.

Message cursor dùng Id giảm dần (**mới → cũ**), điều kiện Id < beforeId, size 1–100 (mặc định 30), lấy size+1 để xác định HasMore. NextCursor là Id cuối trang nếu còn dữ liệu, nếu không null. Không offset hoặc TotalCount.

## Soft delete và composite key

Source mặc định của User/Doctor/Specialty/Review/Message lọc IsDeleted; Doctor/Patient xét User.IsDeleted phù hợp. Các truy vấn lịch sử Appointment không lọc principal đã xóa mềm. Không sửa global query filter/model.

Explicit includeDeleted/includeDeletedUser/IncludeDeletedUsers cho các truy vấn quản trị, lịch sử hoặc khôi phục đã được nêu trong interface. Kiểm tra trùng email/name/slug giữ cả bản ghi deleted vì unique index vẫn giữ giá trị.

UserRole, DoctorSpecialty, ConversationMember dùng phương thức riêng theo composite key, không ép vào BaseEntity. Không tự gán quyền hoặc chuyên khoa chính.

## 17 specific repository

Các repository editable đều có GetByIdAsync với tracking mặc định false, cùng Add/Range và Update/Range, không Remove. Chữ ký đầy đủ nằm trong Application/Interfaces/Repositories.

### UserRepository

Users/UserRoles/Roles. GetByEmailAsync và GetByNormalizedEmailAsync nhận **email đã chuẩn hóa**, so sánh NormalizedEmail; không tự chuẩn hóa. GetWithRoles trả entity nội bộ có hash phục vụ auth tương lai, không là API response. Search trả UserSummary không hash, lọc tên/email/trạng thái/role. EmailExists giữ bản ghi deleted và hỗ trợ excludeId. RemoveRole chỉ xóa join row.

- GetByEmailAsync
- GetByNormalizedEmailAsync
- GetWithRolesAsync
- SearchAsync
- EmailExistsAsync
- AddRoleAsync
- RemoveRole

### RoleRepository

Roles/UserRoles, chỉ đọc, không cung cấp thao tác tạo/xóa default role.

- GetByIdAsync
- GetByNameAsync
- GetByUserIdAsync

### RefreshTokenRepository

Chỉ truy vấn hash, không tạo token/rotation. Active: ExpiresAt > utcNow và RevokedAt null. Family query paged. Active list giới hạn 1–100; tracking chọn rõ.

- GetByTokenHashAsync
- GetActiveByUserIdAsync
- GetByFamilyIdAsync

### PasswordResetTokenRepository

Active: ExpiresAt > utcNow, UsedAt null và RevokedAt null; active list có limit. Không đổi mật khẩu/gửi email.

- GetByTokenHashAsync
- GetActiveByUserIdAsync

### SpecialtyRepository

GetActive chỉ active/chưa deleted, giới hạn 1–100 và trả SpecialtySummary. Existence bao gồm deleted và cho excludeId.

- GetBySlugAsync
- GetActiveAsync
- NameExistsAsync
- SlugExistsAsync

### DoctorRepository

Users/Doctors/DoctorSpecialties/Specialties. Search/GetWithSpecialties trả DoctorSummary không hash, chỉ project chuyên khoa quan hệ active và chuyên khoa active/chưa deleted. Search active=true yêu cầu cả doctor và user active; false là ít nhất một trong hai inactive. Sort name/fee tăng/fee giảm/experience giảm. Không tải review để tính rating. AddSpecialty không tự đổi chuyên khoa chính.

- GetByUserIdAsync
- GetWithSpecialtiesAsync
- GetBySpecialtyIdAsync
- SearchAsync
- AddSpecialtyAsync

### PatientRepository

Users/Patients. GetWithUser và Search trả PatientSummary gồm Id/UserId/FullName/Email/IsActive, không lấy PasswordHash hoặc thông tin cá nhân dư. GetByUserId trả profile để sửa khi tracking.

- GetByUserIdAsync
- GetWithUserAsync
- SearchAsync

### DoctorScheduleRepository

DoctorSchedules, DateOnly; khoảng ngày inclusive và có lọc activeOnly. Không tạo slot.

- GetByDoctorAndDateAsync
- GetByDoctorIdAsync
- GetByDateRangeAsync
- ScheduleExistsAsync

### TimeSlotRepository

TimeSlots/DoctorSchedules/Doctors/Users/Appointments. Availability: slot không blocked; schedule, doctor và user active/chưa deleted; không có Status 0/1/2/5. HasAppointments kiểm tra **mọi lịch sử**, không chỉ đang chiếm chỗ. Truy vấn không bảo đảm đặt được do race condition; không tự kiểm tra quá khứ.

- GetByScheduleIdAsync
- GetAvailableSlotsAsync
- GetWithScheduleAsync
- HasAppointmentsAsync

### AppointmentRepository

Appointments/TimeSlots/DoctorSchedules. Search và các danh sách paged, lọc ngày khám theo WorkDate, giữ lịch sử khi principal deleted. IsTimeSlotBooked dùng 0/1/2/5. Overlap đúng patient/ngày, start < existingEnd và existingStart < end, loại trừ currentId tùy chọn, xét cùng tập trạng thái chiếm chỗ. Hai khoảng liền kề không overlap; không có orchestration nghiệp vụ.

- GetByCodeAsync
- GetByPatientIdAsync
- GetByDoctorIdAsync
- GetByTimeSlotIdAsync
- IsTimeSlotBookedAsync
- HasOverlappingAppointmentAsync
- SearchAsync

### AppointmentStatusHistoryRepository

Chỉ đọc/thêm; query paged theo ChangedAt tăng rồi Id tăng. Không tự đổi trạng thái Appointment.

- GetByAppointmentIdAsync

### NotificationRepository

Danh sách người dùng chỉ PublishedAt khác null, <=utcNow và ScheduledAt null/<=utcNow. Due: chưa published và scheduled null/đã đến hạn. Pending emails: đã published/đến lịch, EmailStatus Pending hoặc Failed, RetryCount < maxRetries. Job queries bounded 1–100, không claim job/gửi email. Không trả toàn bảng.

- GetByUserIdAsync
- GetUnreadAsync
- CountUnreadAsync
- GetDueNotificationsAsync
- GetPendingEmailsAsync
- GetByDeduplicationKeyAsync

### ReviewRepository

DoctorId lấy qua Appointment. Danh sách doctor gồm mọi moderation chưa deleted mặc định; published list/AVG/COUNT chỉ Published và chưa deleted. AVG trả double? null khi chưa có đánh giá. Giá tiền vẫn decimal. GetByAppointmentId có includeDeleted để phục hồi cùng bản ghi.

- GetByAppointmentIdAsync
- GetByDoctorIdAsync
- GetPublishedReviewsAsync
- GetAverageRatingAsync
- CountByDoctorIdAsync

### ConversationRepository

GetByAppointmentId chỉ Type=Appointment. Danh sách user sắp LastMessageAt ?? CreatedAt giảm rồi Id giảm; activeMembersOnly mặc định true cũng lọc phòng inactive. isArchived mặc định false, null lấy cả hai. IsMember chỉ là dữ liệu phục vụ auth; activeOnly xét LeftAt null. Không tự cho phép gia nhập phòng.

- GetByAppointmentIdAsync
- GetByUserIdAsync
- IsMemberAsync
- GetMembersAsync
- AddMemberAsync

### MessageRepository

Truy vấn cursor luôn theo đúng ConversationId; loại soft-deleted khỏi hiển thị/unread. GetByClientMessageId kết hợp SenderId và giữ cả deleted để dedup. Unread cần membership chưa rời, Id > LastReadMessageId (null=0), bỏ tin chính người dùng gửi; không có membership thì 0.

- GetByConversationIdAsync
- GetLatestMessagesAsync
- GetMessagesBeforeIdAsync
- GetByClientMessageIdAsync
- CountUnreadAsync

### AuditLogRepository

Chỉ append và query paged, lọc User/Action/Entity/time/IsSuccess; thời gian [FromUtc,ToUtc), thứ tự CreatedAt/Id giảm. Không tự sinh audit hoặc sanitize bí mật; caller ở giai đoạn audit phải loại dữ liệu nhạy cảm.

- GetByUserIdAsync
- GetByEntityAsync
- GetByDateRangeAsync
- SearchAsync

### StatisticsRepository

Chỉ đọc Users/Doctors/Patients/Appointments/TimeSlots/DoctorSchedules/Specialties, không bảng riêng. CountPatients/Doctors loại profile/account deleted, activeOnly tùy chọn. CountAppointments giữ lịch sử. Nhóm Status/WorkDate/Specialty chạy SQL GROUP BY COUNT, không tính doanh thu. DateOnly range inclusive, nhóm ngày khám qua TimeSlot.DoctorSchedule.WorkDate chứ không CreatedAt.

- CountPatientsAsync
- CountDoctorsAsync
- CountAppointmentsAsync
- GetAppointmentsByStatusAsync
- GetAppointmentsByPeriodAsync
- GetAppointmentsBySpecialtyAsync

## CancellationToken và lỗi

Mọi I/O async truyền token xuống EF, bao gồm Count/Items và các aggregate. Không Task.Run/.Result/.Wait/async void, không chạy song song hai query trên cùng DbContext. utcNow/range datetime cần DateTimeKind.Utc, sai kind bị từ chối, không âm thầm chuyển múi giờ.

Single query không có dữ liệu trả null; list rỗng trả collection rỗng. Không bắt mọi lỗi rồi trả false; DbUpdateException/ConcurrencyException đi lên UoW/service. Không trả HTTP status/IActionResult, không bật sensitive logging.

## Ví dụ service tương lai (chỉ minh họa, chưa tạo service)

```csharp
// Inject IUserRepository users và IUnitOfWork unitOfWork.
var user = await users.GetByIdAsync(userId, tracking: true, cancellationToken: cancellationToken);
if (user is null) return;
user.FullName = validatedName; // Service thực tế phải kiểm tra quyền và validation.
await unitOfWork.SaveChangesAsync(cancellationToken);
```

Ví dụ với Expression cho generic read danh mục Role:
```csharp
var roles = await roleReader.FindAsync(x => x.Name == roleName, cancellationToken: cancellationToken);
```

Repository không thay thế authorization. Chỉ service/API tương lai quyết định quyền theo role/ownership. Không trả entity authentication trực tiếp ra API.
