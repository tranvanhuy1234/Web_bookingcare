# Thiết kế Database BookingCare

SQL Server Code First, EF Core 10.0.15, database BookingCareDB, đúng 19 bảng nghiệp vụ. __EFMigrationsHistory là bảng kỹ thuật của EF, không tính là bảng nghiệp vụ thứ 20. EF migrations là nguồn chuẩn; database/BookingCareDB.sql được sinh idempotent từ EF.

## Quy ước và bảo toàn lịch sử

Tên bảng số nhiều PascalCase, entity số ít. Id int/bigint IDENTITY(1,1); bảng trung gian có composite PK. Chuỗi Unicode có giới hạn, chỉ Biography, Messages.Content và AuditLogs.OldValues/NewValues dùng nvarchar(max). Tiền decimal(18,2); ngày DateOnly/date; giờ TimeOnly/time(0); thời điểm datetime2 lưu UTC; enum int; concurrency rowversion.

Mọi FK dùng NoAction. Khi có bản ghi tham chiếu, SQL Server từ chối xóa principal. Quy định không xóa vật lý lịch hẹn, append-only cho lịch sử/audit, quyền sở hữu và phạm vi truy cập là chính sách Application cần thực thi ở giai đoạn sau; NoAction không phải một cơ chế cấm mọi DELETE/UPDATE trực tiếp.

Xóa mềm chỉ áp dụng Users, Doctors, Specialties, Reviews, Messages. Không dùng global query filter vì required navigation có thể làm mất lịch sử khỏi kết quả. Giai đoạn 3 phải thiết kế truy vấn rõ ràng; không tự chuyển mọi Deleted entity thành soft delete. IsDeleted/DeletedAt được caller nghiệp vụ quản lý, không phải timestamp interceptor.

## Tổng quan

| Bảng | Mục đích |
| --- | --- |
| Users | Tài khoản dùng chung cho mọi vai trò; chỉ lưu hash mật khẩu, hỗ trợ khóa tài khoản và xóa mềm. |
| Roles | Danh mục vai trò quản lý bằng database, không thay bằng enum. |
| UserRoles | Gán nhiều vai trò cho tài khoản, lưu người thực hiện gán. |
| RefreshTokens | Hash refresh token, vòng đời, token family và liên kết rotation; chưa có token service. |
| PasswordResetTokens | Hash token khôi phục mật khẩu, thời gian hết hạn, sử dụng và thu hồi. |
| Specialties | Danh mục chuyên khoa, slug, trạng thái và lịch sử xóa mềm. |
| Doctors | Hồ sơ bác sĩ mở rộng từ User; không lặp thông tin tài khoản, không chứa SpecialtyId hay rating tổng hợp. |
| DoctorSpecialties | Liên kết bác sĩ–chuyên khoa, giữ lịch sử và đánh dấu chuyên khoa chính đang hoạt động. |
| Patients | Hồ sơ bệnh nhân mở rộng từ User, không có bệnh án, tiền sử hoặc đơn thuốc. |
| DoctorSchedules | Ngày làm việc của bác sĩ, bảo vệ cập nhật bằng rowversion. |
| TimeSlots | Khung khám đúng 30 phút trong cùng ngày; không có IsBooked. |
| Appointments | Lịch hẹn và giá khám tại thời điểm đặt; giữ lịch sử, không xóa mềm. |
| AppointmentStatusHistories | Lịch sử thay đổi trạng thái theo hướng append-only; người thay đổi có thể null cho hệ thống. |
| Notifications | Thông báo trong ứng dụng, lịch phát hành và trạng thái gửi email; chưa có dịch vụ gửi. |
| Reviews | Một đánh giá cho một lịch hẹn, có phản hồi bác sĩ, kiểm duyệt và xóa mềm. |
| Conversations | Phòng trao đổi; một lịch hẹn có tối đa một phòng loại Appointment. |
| ConversationMembers | Thành viên phòng, mốc đọc tin và thời gian tham gia/rời phòng. |
| Messages | Nội dung hoặc thông tin tham chiếu tệp; chỉ có EditedAt, không có UpdatedAt. |
| AuditLogs | Nhật ký theo hướng append-only; dữ liệu JSON phải được loại bỏ thông tin nhạy cảm trước khi ghi. |

## Chi tiết bảng

### Users

Tài khoản dùng chung cho mọi vai trò; chỉ lưu hash mật khẩu, hỗ trợ khóa tài khoản và xóa mềm.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| FullName | NVARCHAR(100) | NOT NULL | Họ tên |
| Email | NVARCHAR(255) | NOT NULL | Email gốc |
| NormalizedEmail | NVARCHAR(255) | UNIQUE, NOT NULL | Email đã chuẩn hóa, dùng kiểm tra duy nhất |
| PasswordHash | NVARCHAR(512) | NOT NULL | Hash mật khẩu; không lưu mật khẩu gốc |
| PhoneNumber | NVARCHAR(20) | NULL | Số điện thoại |
| AvatarUrl | NVARCHAR(500) | NULL | URL ảnh đại diện |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| IsEmailVerified | BIT | DEFAULT 0 | Đã xác minh email |
| FailedLoginAttempts | INT | DEFAULT 0 | Số lần đăng nhập thất bại |
| LockoutEnd | DATETIME2 | NULL | Mốc hết khóa UTC |
| LastLoginAt | DATETIME2 | NULL | Lần đăng nhập cuối UTC |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |
| IsDeleted | BIT | DEFAULT 0 | Đánh dấu xóa mềm |
| DeletedAt | DATETIME2 | NULL | Thời điểm xóa mềm UTC |

Index cấu hình tường minh:

- IX_Users_NormalizedEmail: (NormalizedEmail), unique.

Check constraint:

- CK_Users_FailedLoginAttempts: `[FailedLoginAttempts] >= 0`.


### Roles

Danh mục vai trò quản lý bằng database, không thay bằng enum.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| Name | NVARCHAR(50) | UNIQUE, NOT NULL | Tên hiển thị/danh mục |
| Description | NVARCHAR(255) | NULL | Mô tả |

Index cấu hình tường minh:

- IX_Roles_Name: (Name), unique.


### UserRoles

Gán nhiều vai trò cho tài khoản, lưu người thực hiện gán.

PK: **UserId, RoleId** (composite).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| UserId | INT | PK, FK Users | Tài khoản liên quan |
| RoleId | INT | PK, FK Roles | Vai trò được gán |
| AssignedAt | DATETIME2 | NOT NULL | Thời điểm gán UTC |
| AssignedByUserId | INT | FK Users, NULL | Tài khoản thực hiện gán |

Foreign key (đều NoAction):

- FK_UserRoles_Users_UserId: (UserId) → Users (Id).
- FK_UserRoles_Roles_RoleId: (RoleId) → Roles (Id).
- FK_UserRoles_Users_AssignedByUserId: (AssignedByUserId) → Users (Id).


### RefreshTokens

Hash refresh token, vòng đời, token family và liên kết rotation; chưa có token service.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| UserId | INT | FK Users | Tài khoản liên quan |
| TokenHash | NVARCHAR(128) | UNIQUE, NOT NULL | Giá trị hash token; không lưu token gốc |
| ExpiresAt | DATETIME2 | NOT NULL | Thời điểm hết hạn UTC |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| RevokedAt | DATETIME2 | NULL | Thời điểm thu hồi UTC |
| ReplacedByTokenId | BIGINT | FK RefreshTokens, NULL | Token thay thế trong chuỗi rotation |
| TokenFamilyId | UNIQUEIDENTIFIER | NOT NULL | Định danh họ token |
| IpAddress | NVARCHAR(45) | NULL | Địa chỉ IP IPv4/IPv6 |
| UserAgent | NVARCHAR(500) | NULL | Thông tin client |

Foreign key (đều NoAction):

- FK_RefreshTokens_Users_UserId: (UserId) → Users (Id).
- FK_RefreshTokens_RefreshTokens_ReplacedByTokenId: (ReplacedByTokenId) → RefreshTokens (Id).

Index cấu hình tường minh:

- IX_RefreshTokens_TokenHash: (TokenHash), unique.
- IX_RefreshTokens_UserId_ExpiresAt: (UserId, ExpiresAt), non-unique.

Check constraint:

- CK_RefreshTokens_Expiration: `[ExpiresAt] > [CreatedAt]`.


### PasswordResetTokens

Hash token khôi phục mật khẩu, thời gian hết hạn, sử dụng và thu hồi.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| UserId | INT | FK Users | Tài khoản liên quan |
| TokenHash | NVARCHAR(128) | UNIQUE, NOT NULL | Giá trị hash token; không lưu token gốc |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| ExpiresAt | DATETIME2 | NOT NULL | Thời điểm hết hạn UTC |
| UsedAt | DATETIME2 | NULL | Thời điểm sử dụng UTC |
| RevokedAt | DATETIME2 | NULL | Thời điểm thu hồi UTC |

Foreign key (đều NoAction):

- FK_PasswordResetTokens_Users_UserId: (UserId) → Users (Id).

Index cấu hình tường minh:

- IX_PasswordResetTokens_TokenHash: (TokenHash), unique.

Check constraint:

- CK_PasswordResetTokens_Expiration: `[ExpiresAt] > [CreatedAt]`.


### Specialties

Danh mục chuyên khoa, slug, trạng thái và lịch sử xóa mềm.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| Name | NVARCHAR(100) | UNIQUE, NOT NULL | Tên hiển thị/danh mục |
| Slug | NVARCHAR(150) | UNIQUE, NOT NULL | Định danh URL chuyên khoa |
| Description | NVARCHAR(2000) | NULL | Mô tả |
| ImageUrl | NVARCHAR(500) | NULL | URL ảnh |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| IsDeleted | BIT | DEFAULT 0 | Đánh dấu xóa mềm |
| DeletedAt | DATETIME2 | NULL | Thời điểm xóa mềm UTC |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |

Index cấu hình tường minh:

- IX_Specialties_Name: (Name), unique.
- IX_Specialties_Slug: (Slug), unique.


### Doctors

Hồ sơ bác sĩ mở rộng từ User; không lặp thông tin tài khoản, không chứa SpecialtyId hay rating tổng hợp.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| UserId | INT | FK Users, UNIQUE | Tài khoản liên quan |
| LicenseNumber | NVARCHAR(100) | NULL, UNIQUE khi có giá trị | Số giấy phép hành nghề |
| Qualification | NVARCHAR(100) | NULL | Trình độ/chứng chỉ |
| ExperienceYears | INT | DEFAULT 0 | Số năm kinh nghiệm |
| Biography | NVARCHAR(MAX) | NULL | Giới thiệu dài |
| ConsultationFee | DECIMAL(18,2) | NOT NULL | Giá khám; Appointment giữ giá tại thời điểm đặt |
| Gender | INT | NULL | Giới tính theo enum Gender |
| DateOfBirth | DATE | NULL | Ngày sinh, DateOnly |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| IsDeleted | BIT | DEFAULT 0 | Đánh dấu xóa mềm |
| DeletedAt | DATETIME2 | NULL | Thời điểm xóa mềm UTC |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |

Foreign key (đều NoAction):

- FK_Doctors_Users_UserId: (UserId) → Users (Id). Quan hệ one-to-one với dependent optional từ phía principal.

Index cấu hình tường minh:

- IX_Doctors_UserId: (UserId), unique.
- IX_Doctors_LicenseNumber: (LicenseNumber), unique, filter `[LicenseNumber] IS NOT NULL`.

Check constraint:

- CK_Doctors_ExperienceYears: `[ExperienceYears] >= 0`.
- CK_Doctors_ConsultationFee: `[ConsultationFee] >= 0`.
- CK_Doctors_Gender: `[Gender] IS NULL OR [Gender] BETWEEN 0 AND 2`.


### DoctorSpecialties

Liên kết bác sĩ–chuyên khoa, giữ lịch sử và đánh dấu chuyên khoa chính đang hoạt động.

PK: **DoctorId, SpecialtyId** (composite).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| DoctorId | INT | PK, FK Doctors | Bác sĩ liên quan |
| SpecialtyId | INT | PK, FK Specialties | Chuyên khoa liên quan |
| IsPrimary | BIT | DEFAULT 0 | Chuyên khoa chính |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| AssignedAt | DATETIME2 | NOT NULL | Thời điểm gán UTC |

Foreign key (đều NoAction):

- FK_DoctorSpecialties_Doctors_DoctorId: (DoctorId) → Doctors (Id).
- FK_DoctorSpecialties_Specialties_SpecialtyId: (SpecialtyId) → Specialties (Id).

Index cấu hình tường minh:

- IX_DoctorSpecialties_DoctorId: (DoctorId), unique, filter `[IsPrimary] = 1 AND [IsActive] = 1`.


### Patients

Hồ sơ bệnh nhân mở rộng từ User, không có bệnh án, tiền sử hoặc đơn thuốc.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| UserId | INT | FK Users, UNIQUE | Tài khoản liên quan |
| DateOfBirth | DATE | NULL | Ngày sinh, DateOnly |
| Gender | INT | NULL | Giới tính theo enum Gender |
| Address | NVARCHAR(500) | NULL | Địa chỉ |
| EmergencyContactName | NVARCHAR(100) | NULL | Tên người liên hệ khẩn |
| EmergencyContactPhone | NVARCHAR(20) | NULL | Số điện thoại liên hệ khẩn |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |

Foreign key (đều NoAction):

- FK_Patients_Users_UserId: (UserId) → Users (Id). Quan hệ one-to-one với dependent optional từ phía principal.

Index cấu hình tường minh:

- IX_Patients_UserId: (UserId), unique.

Check constraint:

- CK_Patients_Gender: `[Gender] IS NULL OR [Gender] BETWEEN 0 AND 2`.


### DoctorSchedules

Ngày làm việc của bác sĩ, bảo vệ cập nhật bằng rowversion.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| DoctorId | INT | FK Doctors | Bác sĩ liên quan |
| WorkDate | DATE | NOT NULL | Ngày làm việc, DateOnly |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| Note | NVARCHAR(500) | NULL | Ghi chú |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |
| RowVersion | ROWVERSION | NOT NULL | Token concurrency do SQL Server sinh |

Foreign key (đều NoAction):

- FK_DoctorSchedules_Doctors_DoctorId: (DoctorId) → Doctors (Id).

Index cấu hình tường minh:

- IX_DoctorSchedules_DoctorId_WorkDate: (DoctorId, WorkDate), unique.


### TimeSlots

Khung khám đúng 30 phút trong cùng ngày; không có IsBooked.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| DoctorScheduleId | INT | FK DoctorSchedules | Ngày làm việc chứa khung giờ |
| StartTime | TIME(0) | NOT NULL | Giờ bắt đầu, TimeOnly |
| EndTime | TIME(0) | NOT NULL | Giờ kết thúc, TimeOnly |
| IsBlocked | BIT | DEFAULT 0 | Khung giờ bị khóa |
| BlockReason | NVARCHAR(255) | NULL | Lý do khóa |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |
| RowVersion | ROWVERSION | NOT NULL | Token concurrency do SQL Server sinh |

Foreign key (đều NoAction):

- FK_TimeSlots_DoctorSchedules_DoctorScheduleId: (DoctorScheduleId) → DoctorSchedules (Id).

Index cấu hình tường minh:

- IX_TimeSlots_DoctorScheduleId_StartTime: (DoctorScheduleId, StartTime), unique.

Check constraint:

- CK_TimeSlots_TimeRange: `[EndTime] > [StartTime]`.
- CK_TimeSlots_Duration: `DATEDIFF(SECOND, [StartTime], [EndTime]) = 1800`.
- CK_TimeSlots_StartAlignment: `DATEPART(MINUTE, [StartTime]) IN (0, 30) AND DATEPART(SECOND, [StartTime]) = 0`.


### Appointments

Lịch hẹn và giá khám tại thời điểm đặt; giữ lịch sử, không xóa mềm.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| AppointmentCode | NVARCHAR(30) | UNIQUE, NOT NULL | Mã lịch hẹn duy nhất |
| PatientId | INT | FK Patients | Hồ sơ bệnh nhân |
| DoctorId | INT | FK Doctors | Bác sĩ liên quan |
| SpecialtyId | INT | FK Specialties | Chuyên khoa liên quan |
| TimeSlotId | INT | FK TimeSlots | Khung giờ khám |
| Status | INT | DEFAULT 0 | Trạng thái lịch hẹn |
| Reason | NVARCHAR(1000) | NULL | Lý do khám, không đưa vào audit log |
| ConsultationFee | DECIMAL(18,2) | NOT NULL | Giá khám; Appointment giữ giá tại thời điểm đặt |
| CancellationReason | NVARCHAR(500) | NULL | Lý do hủy |
| RescheduledFromId | INT | FK Appointments, NULL | Lịch hẹn gốc trước khi đổi lịch |
| ConfirmedAt | DATETIME2 | NULL | Thời điểm xác nhận UTC |
| CancelledAt | DATETIME2 | NULL | Thời điểm hủy UTC |
| CompletedAt | DATETIME2 | NULL | Thời điểm hoàn thành UTC |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |
| RowVersion | ROWVERSION | NOT NULL | Token concurrency do SQL Server sinh |

Foreign key (đều NoAction):

- FK_Appointments_Patients_PatientId: (PatientId) → Patients (Id).
- FK_Appointments_Doctors_DoctorId: (DoctorId) → Doctors (Id).
- FK_Appointments_Specialties_SpecialtyId: (SpecialtyId) → Specialties (Id).
- FK_Appointments_DoctorSpecialties_DoctorId_SpecialtyId: (DoctorId, SpecialtyId) → DoctorSpecialties (DoctorId, SpecialtyId).
- FK_Appointments_TimeSlots_TimeSlotId: (TimeSlotId) → TimeSlots (Id).
- FK_Appointments_Appointments_RescheduledFromId: (RescheduledFromId) → Appointments (Id). Quan hệ one-to-one với dependent optional từ phía principal.

Index cấu hình tường minh:

- IX_Appointments_AppointmentCode: (AppointmentCode), unique.
- IX_Appointments_TimeSlotId: (TimeSlotId), unique, filter `[Status] IN (0, 1, 2, 5)`.
- IX_Appointments_RescheduledFromId: (RescheduledFromId), unique, filter `[RescheduledFromId] IS NOT NULL`.
- IX_Appointments_PatientId_Status: (PatientId, Status), non-unique.
- IX_Appointments_DoctorId_Status: (DoctorId, Status), non-unique.

Check constraint:

- CK_Appointments_Status: `[Status] BETWEEN 0 AND 6`.
- CK_Appointments_ConsultationFee: `[ConsultationFee] >= 0`.


### AppointmentStatusHistories

Lịch sử thay đổi trạng thái theo hướng append-only; người thay đổi có thể null cho hệ thống.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| AppointmentId | INT | FK Appointments | Lịch hẹn liên quan |
| OldStatus | INT | NULL | Trạng thái trước; null cho lần tạo |
| NewStatus | INT | NOT NULL | Trạng thái sau |
| ChangedByUserId | INT | FK Users, NULL | Người thay đổi; null cho hệ thống |
| ChangedAt | DATETIME2 | NOT NULL | Thời điểm thay đổi UTC |
| Note | NVARCHAR(1000) | NULL | Ghi chú |

Foreign key (đều NoAction):

- FK_AppointmentStatusHistories_Appointments_AppointmentId: (AppointmentId) → Appointments (Id).
- FK_AppointmentStatusHistories_Users_ChangedByUserId: (ChangedByUserId) → Users (Id).

Index cấu hình tường minh:

- IX_AppointmentStatusHistories_AppointmentId_ChangedAt: (AppointmentId, ChangedAt), non-unique.

Check constraint:

- CK_AppointmentStatusHistories_OldStatus: `[OldStatus] IS NULL OR [OldStatus] BETWEEN 0 AND 6`.
- CK_AppointmentStatusHistories_NewStatus: `[NewStatus] BETWEEN 0 AND 6`.


### Notifications

Thông báo trong ứng dụng, lịch phát hành và trạng thái gửi email; chưa có dịch vụ gửi.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| UserId | INT | FK Users | Tài khoản liên quan |
| Type | INT | NOT NULL | Loại thông báo/phòng theo enum tương ứng |
| Title | NVARCHAR(200) | NOT NULL | Tiêu đề |
| Content | NVARCHAR(1000) | NOT NULL | Nội dung; kiểm tra quyền đọc tại Application |
| AppointmentId | INT | FK Appointments, NULL | Lịch hẹn liên quan |
| ReferenceType | NVARCHAR(50) | NULL | Loại tham chiếu nghiệp vụ linh hoạt, không phải FK |
| ReferenceId | NVARCHAR(100) | NULL | Mã tham chiếu linh hoạt, Application xác minh |
| IsRead | BIT | DEFAULT 0 | Đã đọc |
| ReadAt | DATETIME2 | NULL | Thời điểm đọc UTC |
| ScheduledAt | DATETIME2 | NULL | Thời điểm dự kiến UTC |
| PublishedAt | DATETIME2 | NULL | Thời điểm phát hành UTC |
| EmailStatus | INT | NOT NULL | Trạng thái gửi email |
| EmailSentAt | DATETIME2 | NULL | Thời điểm gửi email UTC |
| RetryCount | INT | DEFAULT 0 | Số lần thử lại |
| DeduplicationKey | NVARCHAR(200) | NULL, UNIQUE khi có giá trị | Khóa chống tạo thông báo lặp khi có giá trị |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |

Foreign key (đều NoAction):

- FK_Notifications_Users_UserId: (UserId) → Users (Id).
- FK_Notifications_Appointments_AppointmentId: (AppointmentId) → Appointments (Id).

Index cấu hình tường minh:

- IX_Notifications_UserId_IsRead_CreatedAt: (UserId, IsRead, CreatedAt), non-unique.
- IX_Notifications_DeduplicationKey: (DeduplicationKey), unique, filter `[DeduplicationKey] IS NOT NULL`.

Check constraint:

- CK_Notifications_Type: `[Type] BETWEEN 0 AND 9`.
- CK_Notifications_EmailStatus: `[EmailStatus] BETWEEN 0 AND 3`.
- CK_Notifications_RetryCount: `[RetryCount] >= 0`.


### Reviews

Một đánh giá cho một lịch hẹn, có phản hồi bác sĩ, kiểm duyệt và xóa mềm.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | INT | PK, Identity | Định danh tự tăng |
| AppointmentId | INT | FK Appointments, UNIQUE | Lịch hẹn liên quan |
| Rating | INT | NOT NULL | Điểm từ 1 đến 5 |
| Comment | NVARCHAR(2000) | NULL | Nội dung đánh giá |
| DoctorReply | NVARCHAR(2000) | NULL | Phản hồi bác sĩ |
| RepliedAt | DATETIME2 | NULL | Thời điểm phản hồi UTC |
| ModerationStatus | INT | NOT NULL | Trạng thái kiểm duyệt |
| ModeratedByUserId | INT | FK Users, NULL | Người kiểm duyệt |
| ModeratedAt | DATETIME2 | NULL | Thời điểm kiểm duyệt UTC |
| ModerationReason | NVARCHAR(500) | NULL | Lý do kiểm duyệt |
| IsDeleted | BIT | DEFAULT 0 | Đánh dấu xóa mềm |
| DeletedAt | DATETIME2 | NULL | Thời điểm xóa mềm UTC |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| UpdatedAt | DATETIME2 | NULL | Thời điểm sửa UTC; interceptor thiết lập |

Foreign key (đều NoAction):

- FK_Reviews_Appointments_AppointmentId: (AppointmentId) → Appointments (Id). Quan hệ one-to-one với dependent optional từ phía principal.
- FK_Reviews_Users_ModeratedByUserId: (ModeratedByUserId) → Users (Id).

Index cấu hình tường minh:

- IX_Reviews_AppointmentId: (AppointmentId), unique.

Check constraint:

- CK_Reviews_Rating: `[Rating] BETWEEN 1 AND 5`.
- CK_Reviews_ModerationStatus: `[ModerationStatus] BETWEEN 0 AND 3`.


### Conversations

Phòng trao đổi; một lịch hẹn có tối đa một phòng loại Appointment.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| Type | INT | NOT NULL | Loại thông báo/phòng theo enum tương ứng |
| AppointmentId | INT | FK Appointments, NULL | Lịch hẹn liên quan |
| CreatedByUserId | INT | FK Users | Người tạo phòng |
| Title | NVARCHAR(200) | NULL | Tiêu đề |
| IsActive | BIT | DEFAULT 1 | Trạng thái hoạt động |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| LastMessageAt | DATETIME2 | NULL | Mốc tin nhắn cuối UTC; Application quản lý |

Foreign key (đều NoAction):

- FK_Conversations_Appointments_AppointmentId: (AppointmentId) → Appointments (Id).
- FK_Conversations_Users_CreatedByUserId: (CreatedByUserId) → Users (Id).

Index cấu hình tường minh:

- IX_Conversations_AppointmentId: (AppointmentId), unique, filter `[Type] = 1 AND [AppointmentId] IS NOT NULL`.

Check constraint:

- CK_Conversations_Type: `[Type] BETWEEN 0 AND 2`.
- CK_Conversations_AppointmentRequired: `[Type] <> 1 OR [AppointmentId] IS NOT NULL`.


### ConversationMembers

Thành viên phòng, mốc đọc tin và thời gian tham gia/rời phòng.

PK: **ConversationId, UserId** (composite).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| ConversationId | BIGINT | PK, FK Conversations | Phòng trao đổi |
| UserId | INT | PK, FK Users | Tài khoản liên quan |
| JoinedAt | DATETIME2 | NOT NULL | Thời điểm tham gia UTC |
| LeftAt | DATETIME2 | NULL | Thời điểm rời phòng UTC |
| LastReadMessageId | BIGINT | FK Messages, NULL | Tin đã đọc cuối, phải cùng phòng |
| IsMuted | BIT | DEFAULT 0 | Tắt thông báo |
| IsArchived | BIT | DEFAULT 0 | Lưu trữ phòng đối với thành viên |

Foreign key (đều NoAction):

- FK_ConversationMembers_Conversations_ConversationId: (ConversationId) → Conversations (Id).
- FK_ConversationMembers_Users_UserId: (UserId) → Users (Id).
- FK_ConversationMembers_Messages_ConversationId_LastReadMessageId: (ConversationId, LastReadMessageId) → Messages (ConversationId, Id).

Index cấu hình tường minh:

- IX_ConversationMembers_UserId: (UserId), non-unique.

Check constraint:

- CK_ConversationMembers_LeftAt: `[LeftAt] IS NULL OR [LeftAt] >= [JoinedAt]`.


### Messages

Nội dung hoặc thông tin tham chiếu tệp; chỉ có EditedAt, không có UpdatedAt.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| ConversationId | BIGINT | FK Conversations | Phòng trao đổi |
| SenderId | INT | FK Users | Tài khoản gửi và thành viên của phòng |
| ClientMessageId | UNIQUEIDENTIFIER | NOT NULL | Mã client chống gửi lặp theo người gửi |
| MessageType | INT | NOT NULL | Loại nội dung tin |
| Content | NVARCHAR(MAX) | NULL | Nội dung; kiểm tra quyền đọc tại Application |
| AttachmentUrl | NVARCHAR(1000) | NULL | Tham chiếu tệp; không lưu nhị phân |
| AttachmentName | NVARCHAR(255) | NULL | Tên tệp |
| AttachmentSize | BIGINT | NULL | Kích thước tệp không âm |
| AttachmentContentType | NVARCHAR(100) | NULL | MIME type |
| ReplyToMessageId | BIGINT | FK Messages, NULL | Tin được trả lời, phải cùng phòng |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |
| EditedAt | DATETIME2 | NULL | Mốc chỉnh sửa tin UTC; Application quản lý |
| IsDeleted | BIT | DEFAULT 0 | Đánh dấu xóa mềm |
| DeletedAt | DATETIME2 | NULL | Thời điểm xóa mềm UTC |

Foreign key (đều NoAction):

- FK_Messages_Conversations_ConversationId: (ConversationId) → Conversations (Id).
- FK_Messages_Users_SenderId: (SenderId) → Users (Id).
- FK_Messages_ConversationMembers_ConversationId_SenderId: (ConversationId, SenderId) → ConversationMembers (ConversationId, UserId).
- FK_Messages_Messages_ConversationId_ReplyToMessageId: (ConversationId, ReplyToMessageId) → Messages (ConversationId, Id).

Index cấu hình tường minh:

- IX_Messages_SenderId_ClientMessageId: (SenderId, ClientMessageId), unique.

Alternate key AK_Messages_ConversationId_Id trên (ConversationId, Id) phục vụ hai composite FK LastReadMessage/ReplyToMessage và truy vấn theo phòng; unique constraint đã tạo index nên không thêm index non-unique trùng cùng cột.

Check constraint:

- CK_Messages_MessageType: `[MessageType] BETWEEN 0 AND 3`.
- CK_Messages_AttachmentSize: `[AttachmentSize] IS NULL OR [AttachmentSize] >= 0`.
- CK_Messages_TextContent: `[MessageType] <> 0 OR ([Content] IS NOT NULL AND LEN(LTRIM(RTRIM([Content]))) > 0)`.
- CK_Messages_Attachment: `[MessageType] NOT IN (1, 2) OR ([AttachmentUrl] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentUrl]))) > 0 AND [AttachmentName] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentName]))) > 0 AND [AttachmentSize] IS NOT NULL AND [AttachmentSize] >= 0 AND [AttachmentContentType] IS NOT NULL AND LEN(LTRIM(RTRIM([AttachmentContentType]))) > 0)`.


### AuditLogs

Nhật ký theo hướng append-only; dữ liệu JSON phải được loại bỏ thông tin nhạy cảm trước khi ghi.

PK: **Id** (IDENTITY).

| Column | SQL type | Null/default và ràng buộc | Ý nghĩa |
| --- | --- | --- | --- |
| Id | BIGINT | PK, Identity | Định danh tự tăng |
| UserId | INT | FK Users, NULL | Tài khoản liên quan |
| Action | NVARCHAR(100) | NOT NULL | Tên hành động |
| EntityName | NVARCHAR(100) | NULL | Loại đối tượng liên quan |
| EntityId | NVARCHAR(100) | NULL | Định danh đối tượng dạng chuỗi |
| OldValues | NVARCHAR(MAX) | NULL | JSON giá trị cũ đã loại bỏ dữ liệu nhạy cảm |
| NewValues | NVARCHAR(MAX) | NULL | JSON giá trị mới đã loại bỏ dữ liệu nhạy cảm |
| IpAddress | NVARCHAR(45) | NULL | Địa chỉ IP IPv4/IPv6 |
| UserAgent | NVARCHAR(500) | NULL | Thông tin client |
| RequestPath | NVARCHAR(500) | NULL | Đường dẫn request |
| HttpMethod | NVARCHAR(10) | NULL | HTTP method |
| StatusCode | INT | NULL | HTTP status |
| IsSuccess | BIT | NOT NULL | Kết quả hành động |
| CorrelationId | NVARCHAR(100) | NULL | Mã liên kết request |
| CreatedAt | DATETIME2 | NOT NULL | Thời điểm tạo UTC; interceptor thiết lập |

Foreign key (đều NoAction):

- FK_AuditLogs_Users_UserId: (UserId) → Users (Id).

Index cấu hình tường minh:

- IX_AuditLogs_UserId_CreatedAt: (UserId, CreatedAt), non-unique.
- IX_AuditLogs_EntityName_EntityId: (EntityName, EntityId), non-unique.

Check constraint:

- CK_AuditLogs_OldValuesJson: `[OldValues] IS NULL OR ISJSON([OldValues]) = 1`.
- CK_AuditLogs_NewValuesJson: `[NewValues] IS NULL OR ISJSON([NewValues]) = 1`.

## Enum có giá trị ổn định

- **Gender**: Male=0, Female=1, Other=2.
- **AppointmentStatus**: Pending=0, Confirmed=1, Completed=2, Cancelled=3, Rejected=4, NoShow=5, Rescheduled=6.
- **NotificationType**: AppointmentCreated=0, AppointmentConfirmed=1, AppointmentCancelled=2, AppointmentRejected=3, AppointmentReminder=4, AppointmentRescheduled=5, AppointmentCompleted=6, NewMessage=7, NewReview=8, System=9.
- **EmailDeliveryStatus**: NotRequired=0, Pending=1, Sent=2, Failed=3.
- **ConversationType**: Direct=0, Appointment=1, Group=2.
- **MessageType**: Text=0, Image=1, File=2, System=3.
- **ReviewModerationStatus**: Pending=0, Published=1, Hidden=2, Rejected=3.

## Index foreign key theo convention

Ngoài các index liệt kê trên, EF tạo index cho FK chưa được bao phủ bởi PK, alternate key hoặc prefix của index hiện có (ví dụ AssignedByUserId, ChangedByUserId, ModeratedByUserId và hai tham chiếu tin nhắn). Không thêm index trùng chỉ để lặp lại quy ước. Danh sách thực tế nằm trong SQL script và sys.indexes.

## Seed

Chỉ có Roles: 1/Admin/Quản trị viên, 2/Doctor/Bác sĩ, 3/Patient/Bệnh nhân. Không seed user, password, token, bệnh nhân, dữ liệu sức khỏe, tin nhắn hoặc audit log. Dữ liệu giả trong test thuộc database riêng.

## Migration và mở rộng

Tám migration tăng dần: InitialCreate, AddMedicalProfiles, AddDoctorSchedules, AddAppointments, AddNotifications, AddReviews, AddChat, AddAuditLogs. Mỗi nhóm được thêm model/configuration trước khi sinh migration; không có migration rỗng. Chat tạo Conversations, ConversationMembers, Messages rồi bổ sung FK LastReadMessage để xử lý quan hệ vòng mà không cascade.

Thay đổi tiếp theo phải bổ sung migration mới, giữ lịch sử và kiểm tra script trước khi áp dụng. Không tự migrate lúc API khởi động. Thêm bảng thứ 20 hoặc dữ liệu cá nhân ngoài thiết kế cần yêu cầu mới.

## Giới hạn của ràng buộc

Unique index khung giờ chặn hai bản ghi chiếm chỗ cả khi ghi đồng thời, nhưng không đảm bảo quyền truy cập, kiểm tra lịch quá khứ, trạng thái hoạt động, bệnh nhân trùng giờ hoặc Doctor của TimeSlot. RowVersion phát hiện cập nhật cũ, không thay thế transaction và unique constraint. Xem BusinessRules.md.
