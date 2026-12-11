> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo giai đoạn 2 — Database & Entity Framework Core

## A. Tổng quan

Đã hoàn thành giai đoạn 2 về mã nguồn và database thực tế trong workspace D:\datlichkhambenh. Giữ .NET 10 (SDK 10.0.101), EF Core 10.0.15 và kiến trúc monolith/Clean Architecture. Có 19 entity, 7 enum, 19 configuration, AppDbContext, DI, timestamp interceptor, seed role, 8 migration và SQL script.

Đã tạo BookingCareDB trên SQL Server local được xác minh từ cấu hình hiện có. Trước triển khai database chưa tồn tại; không xóa/reset database hoặc dữ liệu. SQL Server instance xác nhận là Admin-PC, ProductVersion 16.0.1000.6, kết nối qua localhost. Xem [bằng chứng truy vấn](Phase2Verification.txt).

Phạm vi chưa thực hiện: repository/interface, Unit of Work, auth/JWT/password/token service, CRUD/business API, đặt lịch thực tế, SignalR, chat/email/notification service, background job, audit nghiệp vụ, dashboard và giao diện mới. Đây là các phần ngoài phạm vi giai đoạn 2.

Vấn đề đã xử lý: sandbox ban đầu chặn tải dotnet-ef và kết nối SQL local báo lỗi SSL/security package; cùng kết nối hoạt động khi chạy với quyền cần thiết. Local dotnet-ef 10.0.15 đã cài. Hai cảnh báo trong test (API EF obsolete và xUnit analyzer) đã sửa. Kiểm tra snapshot ngay sau migrations add với assembly cũ từng báo pending; đã build lại và xác nhận không pending. Không còn lỗi được biết trong phạm vi kiểm tra cuối.

Không sửa lỗi nền tảng giai đoạn 1 ngoài thay đổi cần cho EF. Baseline trước thay đổi build 0 warning/0 error. Workspace không có .git, vì vậy không có git status/diff hoặc thông tin staged/uncommitted để báo; không khởi tạo/reset/commit/push Git.

## B. Cấu trúc mã nguồn và thay đổi

### File mới

- Domain/Common: BaseEntity.cs, AuditableEntity.cs, SoftDeletableEntity.cs.
- Domain/Entities: User.cs, Role.cs, UserRole.cs, RefreshToken.cs, PasswordResetToken.cs, Specialty.cs, Doctor.cs, DoctorSpecialty.cs, Patient.cs, DoctorSchedule.cs, TimeSlot.cs, Appointment.cs, AppointmentStatusHistory.cs, Notification.cs, Review.cs, Conversation.cs, ConversationMember.cs, Message.cs, AuditLog.cs.
- Domain/Enums: Gender.cs, AppointmentStatus.cs, NotificationType.cs, EmailDeliveryStatus.cs, ConversationType.cs, MessageType.cs, ReviewModerationStatus.cs.
- Infrastructure/Data/AppDbContext.cs.
- Infrastructure/Data/Configurations: UserConfiguration.cs, RoleConfiguration.cs, UserRoleConfiguration.cs, RefreshTokenConfiguration.cs, PasswordResetTokenConfiguration.cs, SpecialtyConfiguration.cs, DoctorConfiguration.cs, DoctorSpecialtyConfiguration.cs, PatientConfiguration.cs, DoctorScheduleConfiguration.cs, TimeSlotConfiguration.cs, AppointmentConfiguration.cs, AppointmentStatusHistoryConfiguration.cs, NotificationConfiguration.cs, ReviewConfiguration.cs, ConversationConfiguration.cs, ConversationMemberConfiguration.cs, MessageConfiguration.cs, AuditLogConfiguration.cs.
- Infrastructure/Data/Interceptors/AuditableEntityInterceptor.cs.
- Infrastructure/Data/Seed/RoleSeed.cs.
- Infrastructure/Migrations: 8 migration, 8 Designer và AppDbContextModelSnapshot.cs do EF sinh.
- Tests/IntegrationTests/Data: SqlServerFixture.cs, TestScenario.cs, DatabaseModelTests.cs, SqlServerConstraintTests.cs, MigrationTests.cs.
- .config/dotnet-tools.json.
- database/BookingCareDB.sql.
- docs/DatabaseDesign.md, ERD.md, BusinessRules.md, Phase2Report.md, Phase2Verification.txt.

### File chỉnh sửa

- API/Program.cs: truyền IConfiguration cho AddInfrastructure.
- API/BookingCare.API.csproj: EF Design 10.0.15 private phục vụ startup design-time.
- Infrastructure/DependencyInjection.cs: SQL Server DbContext và interceptor scoped, connection từ configuration, migration assembly.
- Infrastructure/BookingCare.Infrastructure.csproj: Configuration.Abstractions 10.0.15.
- Tests/BookingCare.Tests.csproj: reference Infrastructure để kiểm tra EF.
- README.md, docs/Architecture.md, DevelopmentGuide.md, Roadmap.md, database/README.md.

Không thay mã nguồn frontend, Application, health endpoint hoặc các reference production đã thống nhất. Giữ các thư mục của giai đoạn 1 và tài liệu Phase1Report như bản ghi lịch sử.

### Package và công cụ

- Bổ sung Microsoft.EntityFrameworkCore.Design 10.0.15 vào API với PrivateAssets=all.
- Bổ sung Microsoft.Extensions.Configuration.Abstractions 10.0.15 vào Infrastructure.
- Giữ EF SqlServer/Design Infrastructure 10.0.15, DI abstractions Application 10.0.15, Swagger 11.0.1, xUnit 2.9.3/Test.Sdk 17.14.1 và các package test đã có.
- Local tool dotnet-ef 10.0.15; không thay global tool 10.0.12.
- Không thêm EF Tools/Identity/MediatR/InMemory hoặc npm package.

## C. Database

19 bảng và PK:

| Bảng | PK |
| --- | --- |
| Users | Id (INT IDENTITY) |
| Roles | Id (INT IDENTITY) |
| UserRoles | UserId, RoleId |
| RefreshTokens | Id (BIGINT IDENTITY) |
| PasswordResetTokens | Id (BIGINT IDENTITY) |
| Specialties | Id (INT IDENTITY) |
| Doctors | Id (INT IDENTITY) |
| DoctorSpecialties | DoctorId, SpecialtyId |
| Patients | Id (INT IDENTITY) |
| DoctorSchedules | Id (INT IDENTITY) |
| TimeSlots | Id (INT IDENTITY) |
| Appointments | Id (INT IDENTITY) |
| AppointmentStatusHistories | Id (BIGINT IDENTITY) |
| Notifications | Id (BIGINT IDENTITY) |
| Reviews | Id (INT IDENTITY) |
| Conversations | Id (BIGINT IDENTITY) |
| ConversationMembers | ConversationId, UserId |
| Messages | Id (BIGINT IDENTITY) |
| AuditLogs | Id (BIGINT IDENTITY) |

Composite PK gồm UserRoles(UserId,RoleId), DoctorSpecialties(DoctorId,SpecialtyId), ConversationMembers(ConversationId,UserId).

Danh sách đầy đủ 34 FK, các index, check và từng cột được ghi trong [DatabaseDesign.md](DatabaseDesign.md). [ERD.md](ERD.md) thể hiện đủ 19 bảng. Tên thực thi khớp [database/BookingCareDB.sql](../database/BookingCareDB.sql). Tất cả FK NoAction; 0 cascade, 0 disabled/untrusted FK.

Composite FK:
- Appointments(DoctorId,SpecialtyId) → DoctorSpecialties.
- Messages(ConversationId,SenderId) → ConversationMembers.
- Messages(ConversationId,ReplyToMessageId) → Messages(ConversationId,Id).
- ConversationMembers(ConversationId,LastReadMessageId) → Messages(ConversationId,Id).

Alternate key Messages(ConversationId,Id) vừa bảo đảm tham chiếu cùng phòng vừa cung cấp index thứ tự ConversationId/Id; không thêm index cùng cột trùng lặp.

Các filtered unique index đã kiểm tra trên SQL Server:
- Doctors.LicenseNumber khi khác null.
- DoctorSpecialties.DoctorId khi IsPrimary=1 và IsActive=1.
- Appointments.TimeSlotId khi Status IN (0,1,2,5); SQL Server chấp nhận và ngăn hai lần ghi đồng thời.
- Appointments.RescheduledFromId khi khác null.
- Notifications.DeduplicationKey khi khác null.
- Conversations.AppointmentId khi Type=1 và AppointmentId khác null.

Có 28 check constraint cấu hình tường minh, gồm giới hạn enum, giá/kinh nghiệm/số lần thử không âm, token expiry, rating, khung 30 phút, chat content/attachment và JSON audit. Miền enum:
- Gender: Male=0, Female=1, Other=2.
- AppointmentStatus: Pending=0, Confirmed=1, Completed=2, Cancelled=3, Rejected=4, NoShow=5, Rescheduled=6.
- NotificationType: AppointmentCreated=0, AppointmentConfirmed=1, AppointmentCancelled=2, AppointmentRejected=3, AppointmentReminder=4, AppointmentRescheduled=5, AppointmentCompleted=6, NewMessage=7, NewReview=8, System=9.
- EmailDeliveryStatus: NotRequired=0, Pending=1, Sent=2, Failed=3.
- ConversationType: Direct=0, Appointment=1, Group=2.
- MessageType: Text=0, Image=1, File=2, System=3.
- ReviewModerationStatus: Pending=0, Published=1, Hidden=2, Rejected=3.

Seed duy nhất: Role 1/Admin/Quản trị viên, 2/Doctor/Bác sĩ, 3/Patient/Bệnh nhân. BookingCareDB không có user seed, password mặc định hoặc dữ liệu sức khỏe.

## D. Entity Framework Core

AppDbContext dùng DbContextOptions qua constructor, 19 DbSet, ApplyConfigurationsFromAssembly. Toàn bộ mapping đặt trong 19 configuration Infrastructure; Domain không reference EF/ASP.NET/SQL Server.

AddInfrastructure(configuration) đăng ký AppDbContext Scoped, SQL Server provider, migration assembly Infrastructure và AuditableEntityInterceptor Scoped. API là composition root, AddApplication giữ nguyên. Không hard-code connection trong DbContext, không bật sensitive logging và không migrate tự động khi khởi động.

Interceptor hỗ trợ SaveChanges/SaveChangesAsync, CreatedAt UTC khi thêm, bảo vệ CreatedAt khi sửa, UpdatedAt UTC chỉ khi entity có cột đó. Không bổ sung UpdatedAt cho Message/history/audit; không đổi EditedAt, ChangedAt, AssignedAt hoặc tạo audit nghiệp vụ.

Soft delete chỉ có ở User/Doctor/Specialty/Review/Message. Không global query filter và không tự chuyển mọi Delete thành soft delete. Chính sách truy vấn hoạt động/lịch sử sẽ được xây dựng tường minh ở giai đoạn 3. Append-only và không xóa vật lý Appointment là chính sách nghiệp vụ/permission phải bảo vệ ở giai đoạn sau; NoAction chỉ ngăn xóa khi còn dependent, không cấm mọi truy vấn SQL trực tiếp.

## E. Migration

| Migration | Bảng thêm | Trạng thái BookingCareDB |
| --- | --- | --- |
| 20261208150023_InitialCreate | Users, Roles, UserRoles, RefreshTokens, PasswordResetTokens | Đã áp dụng |
| 20261208150049_AddMedicalProfiles | Doctors, Patients, Specialties, DoctorSpecialties | Đã áp dụng |
| 20261208150108_AddDoctorSchedules | DoctorSchedules, TimeSlots | Đã áp dụng |
| 20261208150133_AddAppointments | Appointments, AppointmentStatusHistories | Đã áp dụng |
| 20261208150149_AddNotifications | Notifications | Đã áp dụng |
| 20261208150209_AddReviews | Reviews | Đã áp dụng |
| 20261208150230_AddChat | Conversations, ConversationMembers, Messages | Đã áp dụng |
| 20261208150254_AddAuditLogs | AuditLogs | Đã áp dụng |

Mỗi nhóm được thêm entity/configuration và sinh migration trước khi thêm nhóm kế tiếp. Không tạo toàn bộ model rồi sinh migration rỗng; không chỉnh giả snapshot. Đã review Up/Down và SQL. AddChat xử lý FK vòng bằng AddForeignKey sau khi tạo đủ bảng.

SQL idempotent: database/BookingCareDB.sql, sinh từ EF và đã kiểm tra reapply trên DB test đã migrate. Có PK/FK/composite/alternate key/index/filter/check/default, seed và __EFMigrationsHistory. Không chứa CREATE DATABASE/USE, nên khi dùng SSMS cần chọn đúng database đích.

Migrations list xác nhận đủ 8 đã áp dụng; has-pending-model-changes báo không có thay đổi. Không có migration chưa áp dụng. Script rollback cũng đã sinh để review ở backend/TestResults/RollbackReview.sql; không thực thi downgrade/xóa bảng trên database người dùng.

## F. Kiểm thử

| Kiểm tra | Kết quả thực tế |
| --- | --- |
| dotnet restore | Thành công, mọi project up-to-date ở lần cuối |
| dotnet build --no-restore | Thành công, 0 warning, 0 error |
| dotnet test --no-build --no-restore với SQL Server test | 72 Passed, 0 Failed, 0 Skipped |
| dotnet ef migrations list | Đủ 8, đã áp dụng |
| dotnet ef migrations has-pending-model-changes | Không pending |
| dotnet ef migrations script --idempotent | Đã sinh và test reapply |
| dotnet ef database update | Đã áp dụng đủ trên BookingCareDB |
| API khởi động | Thành công trên localhost:5000 |
| GET /api/health | HTTP 200, Healthy / BookingCare API is running |
| Swagger /swagger/index.html | HTTP 200 |
| CORS health | Header cho http://localhost:5173 vẫn đúng |
| Frontend npm run build / npm run lint | Thành công, không đổi frontend |

Kết quả test máy đọc được: backend/TestResults/Phase2.trx (bị .gitignore loại như yêu cầu). Database chạy test cuối: BookingCareDB_Tests_7949158f7cad45a18fdefe211bacc0bd; giữ lại để kiểm tra, không drop. Database test lần trước BookingCareDB_Tests_225bdd0048cf4abaaff6cd13ccc9881c cũng giữ lại; mỗi lần đều được tạo mới, không xóa dữ liệu cũ.

Kiểm chứng SQL Server thật: unique email/role/user-role/doctor/patient/token, expiry và giá/kinh nghiệm âm, chuyên khoa chính, ngày/slot trùng, duration/alignment/qua ngày, appointment code/status/fee/composite FK, slot giữ/nhả chỗ ở cả 7 trạng thái, một lịch thay thế trực tiếp, review/rating, membership/chat identity và same-room FK, nội dung/tệp, notification enum/retry/dedup, audit JSON, bảo vệ quan hệ khi xóa, timestamps sync/async, rowversion cả ba bảng, stale update hai context và hai insert cùng slot. Migration từ DB trống, số bảng/cột khớp model, role seed và idempotent reapply đã kiểm tra.

Model test kiểm tra 19 bảng, không shadow FK, không cascade, decimal precision, không query filter hoặc cột UpdatedAt ngoài thiết kế. Không dùng SQLite/InMemory.

Không tuyên bố đã test booking service, authorization, token rotation, lịch bệnh nhân chồng lấn hoặc bảo mật tệp; các service đó chưa tồn tại. Không có SQL test bị bỏ qua trong lần chạy ghi nhận. Chưa thực thi mọi tổ hợp giá trị/độ dài hoặc downgrade migration trên SQL Server; kiểm tra các miền cốt lõi bằng case biên và metadata không thay thế mọi kiểm thử nghiệp vụ tương lai.

## G. Hướng dẫn người dùng

1. Mở SQL Server Management Studio → Database Engine.
2. Chọn đúng instance đã cấu hình; trong môi trường này localhost trỏ đến Admin-PC. Không tự thay bằng SQLEXPRESS nếu máy không có instance đó.
3. Chọn Windows Authentication hoặc SQL Authentication theo quyền máy; mật khẩu dùng User Secrets/environment, không lưu Git.
4. Connect → Refresh Databases → BookingCareDB → Tables. Có 19 bảng nghiệp vụ và __EFMigrationsHistory. Xem Keys/Indexes/Constraints, kiểm tra Roles có ba dòng.
5. Chạy migration bằng CLI từ gốc:
```powershell
dotnet tool restore
dotnet ef database update --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
```
6. Nếu dùng PMC, cài Tools 10.0.15 khi có nhu cầu rồi Update-Database -Project BookingCare.Infrastructure -StartupProject BookingCare.API. Dự án hiện không cài Tools vì dùng CLI.
7. Nếu lỗi kết nối, kiểm tra service/instance, protocol/port/firewall, authentication mode/quyền và certificate. Không chuyển SQLite để né lỗi SQL Server.

Lệnh chạy backend, frontend, tạo migration, sinh script và test an toàn đầy đủ tại README.md và DevelopmentGuide.md. Health không kiểm tra database.

## H. Quyết định kỹ thuật

- Giữ target net10.0 và EF 10.0.15; thêm local tool cùng phiên bản thay vì thay tool global.
- Thêm Design private cho startup API, Configuration.Abstractions cho DI và reference Infrastructure ở Tests; không thêm package dư.
- Dùng NoAction cho tất cả FK, không dùng global soft-delete filter để bảo toàn lịch sử.
- Alternate key Messages(ConversationId,Id) thay cho index non-unique trùng cột; composite FK kiểm tra sender/read/reply ngay tại SQL Server. Không thêm bảng ngoài 19 bảng đã duyệt.
- Thêm check Gender (0–2 hoặc null), nội dung/metadata tệp và JSON audit; không thay đổi cột hoặc phạm vi nghiệp vụ.
- Thiết kế nullable unique dùng filtered index; giá khám lịch hẹn độc lập với giá Doctor về sau.
- Timestamp chỉ quản lý CreatedAt/UpdatedAt; các timestamp nghiệp vụ khác cần caller giai đoạn sau.
- Test sử dụng database SQL Server mới có prefix bắt buộc, rollback phần lớn case; concurrency commit dữ liệu giả để hai kết nối thực sự cạnh tranh. Không drop database, không dùng dữ liệu người dùng.
- Không bổ sung schema Identity, repository/UoW, service, controller nghiệp vụ hoặc giao diện.
- Dừng ở giai đoạn 2, chờ người dùng kiểm tra/xác nhận giai đoạn 3.

## Cây thư mục thực tế

Bỏ qua bin, obj, node_modules, dist, TestResults, .env local và các thư mục kỹ thuật Git nếu có.
```text
.config/
  dotnet-tools.json
backend/
  BookingCare.API/
    Controllers/
      HealthController.cs
    Extensions/
      .gitkeep
    Middlewares/
      .gitkeep
    Properties/
      launchSettings.json
    appsettings.Development.json
    appsettings.json
    BookingCare.API.csproj
    BookingCare.API.http
    Program.cs
  BookingCare.Application/
    Common/
      .gitkeep
    DTOs/
      Appointments/
        .gitkeep
      Auth/
        .gitkeep
      Doctors/
        .gitkeep
      Patients/
        .gitkeep
      Schedules/
        .gitkeep
      Specialties/
        .gitkeep
    Exceptions/
      .gitkeep
    Interfaces/
      Repositories/
        .gitkeep
      Security/
        .gitkeep
      Services/
        .gitkeep
    Mappings/
      .gitkeep
    Services/
      .gitkeep
    Validators/
      .gitkeep
    BookingCare.Application.csproj
    DependencyInjection.cs
  BookingCare.Domain/
    Common/
      .gitkeep
      AuditableEntity.cs
      BaseEntity.cs
      SoftDeletableEntity.cs
    Entities/
      .gitkeep
      Appointment.cs
      AppointmentStatusHistory.cs
      AuditLog.cs
      Conversation.cs
      ConversationMember.cs
      Doctor.cs
      DoctorSchedule.cs
      DoctorSpecialty.cs
      Message.cs
      Notification.cs
      PasswordResetToken.cs
      Patient.cs
      RefreshToken.cs
      Review.cs
      Role.cs
      Specialty.cs
      TimeSlot.cs
      User.cs
      UserRole.cs
    Enums/
      .gitkeep
      AppointmentStatus.cs
      ConversationType.cs
      EmailDeliveryStatus.cs
      Gender.cs
      MessageType.cs
      NotificationType.cs
      ReviewModerationStatus.cs
    Exceptions/
      .gitkeep
    BookingCare.Domain.csproj
  BookingCare.Infrastructure/
    Data/
      Configurations/
        .gitkeep
        AppointmentConfiguration.cs
        AppointmentStatusHistoryConfiguration.cs
        AuditLogConfiguration.cs
        ConversationConfiguration.cs
        ConversationMemberConfiguration.cs
        DoctorConfiguration.cs
        DoctorScheduleConfiguration.cs
        DoctorSpecialtyConfiguration.cs
        MessageConfiguration.cs
        NotificationConfiguration.cs
        PasswordResetTokenConfiguration.cs
        PatientConfiguration.cs
        RefreshTokenConfiguration.cs
        ReviewConfiguration.cs
        RoleConfiguration.cs
        SpecialtyConfiguration.cs
        TimeSlotConfiguration.cs
        UserConfiguration.cs
        UserRoleConfiguration.cs
      Interceptors/
        AuditableEntityInterceptor.cs
      Seed/
        .gitkeep
        RoleSeed.cs
      AppDbContext.cs
    Migrations/
      .gitkeep
      20261208150023_InitialCreate.cs
      20261208150023_InitialCreate.Designer.cs
      20261208150049_AddMedicalProfiles.cs
      20261208150049_AddMedicalProfiles.Designer.cs
      20261208150108_AddDoctorSchedules.cs
      20261208150108_AddDoctorSchedules.Designer.cs
      20261208150133_AddAppointments.cs
      20261208150133_AddAppointments.Designer.cs
      20261208150149_AddNotifications.cs
      20261208150149_AddNotifications.Designer.cs
      20261208150209_AddReviews.cs
      20261208150209_AddReviews.Designer.cs
      20261208150230_AddChat.cs
      20261208150230_AddChat.Designer.cs
      20261208150254_AddAuditLogs.cs
      20261208150254_AddAuditLogs.Designer.cs
      AppDbContextModelSnapshot.cs
    Persistence/
      .gitkeep
    Repositories/
      .gitkeep
    Security/
      .gitkeep
    BookingCare.Infrastructure.csproj
    DependencyInjection.cs
  BookingCare.Tests/
    IntegrationTests/
      Data/
        DatabaseModelTests.cs
        MigrationTests.cs
        SqlServerConstraintTests.cs
        SqlServerFixture.cs
        TestScenario.cs
      .gitkeep
    UnitTests/
      Services/
        .gitkeep
      Validators/
        .gitkeep
    BookingCare.Tests.csproj
  BookingCare.sln
database/
  BookingCareDB.sql
  README.md
docs/
  Architecture.md
  BusinessRules.md
  DatabaseDesign.md
  DevelopmentGuide.md
  ERD.md
  Phase1Report.md
  Phase2Report.md
  Phase2Verification.txt
  Roadmap.md
frontend/
  public/
    .gitkeep
  src/
    assets/
      icons/
        .gitkeep
      images/
        .gitkeep
      styles/
        .gitkeep
    components/
      appointment/
        .gitkeep
      common/
        .gitkeep
      doctor/
        .gitkeep
      layout/
        .gitkeep
    constants/
      .gitkeep
    context/
      .gitkeep
    hooks/
      .gitkeep
    layouts/
      .gitkeep
    pages/
      admin/
        .gitkeep
      doctor/
        .gitkeep
      patient/
        .gitkeep
      public/
        HomePage.jsx
    routes/
      AppRoutes.jsx
    services/
      apiClient.js
    utils/
      .gitkeep
    App.jsx
    index.css
    main.jsx
  .env.example
  .gitignore
  .oxlintrc.json
  index.html
  package.json
  package-lock.json
  README.md
  vite.config.js
.gitignore
README.md
```
