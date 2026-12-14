> Quy tắc kiểm thử bắt buộc: không tạo database riêng hoặc SQL container. SQL integration/E2E đã bị chặn; xem [TestingGuide](docs/TestingGuide.md) và [báo cáo](docs/TestingStrategyReport.md).

# BookingCare

Hệ thống đặt lịch khám bệnh trực tuyến cho Admin, Doctor và Patient. Đã triển khai mã nguồn đến giai đoạn 14: Dashboard & Statistics. Xem [Phase14Report](docs/Phase14Report.md) cho tiến độ và các kiểm chứng SQL/fullstack chưa thực hiện. Các mục giai đoạn trước bên dưới là lịch sử.

## Công nghệ và cấu trúc

.NET 10 LTS, ASP.NET Core controller-based Web API, EF Core SQL Server 10.0.15, Swagger UI, xUnit. React JavaScript, Vite, React Router DOM, Fetch API, Hooks; không TypeScript/Redux/Axios/Next.js.

```text
backend/
  BookingCare.sln
  BookingCare.Domain/           # Common: 3 base class; Entities: 19 POCO; Enums: 7 enum
  BookingCare.Application/      # Auth/User/Role services, DTO/validation/mapping, Repository/UoW/storage interfaces
  BookingCare.Infrastructure/
    Data/
      AppDbContext.cs
      Configurations/           # 19 IEntityTypeConfiguration
      Interceptors/             # AuditableEntityInterceptor
      Seed/                     # Chỉ ba role
    Migrations/                 # 8 migration tăng dần, Designer, Snapshot
    Repositories/               # 17 specific và generic helpers
    Persistence/UnitOfWork.cs
    DependencyInjection.cs
  BookingCare.API/              # Health/Auth/Users/Roles controllers, security, Swagger, CORS, avatar static files
  BookingCare.Tests/
    UnitTests/Pagination/
    IntegrationTests/           # Data, Repositories, Persistence, DependencyInjection
frontend/                       # React: auth, profile/avatar, admin user/role management
database/BookingCareDB.sql       # Script idempotent sinh từ migration
docs/                           # DatabaseDesign, ERD, BusinessRules, hướng dẫn và báo cáo
.config/dotnet-tools.json        # Local dotnet-ef 10.0.15
```

Domain độc lập framework/project khác. Application → Domain. Infrastructure → Application/Domain. API → Application/Infrastructure. Tests reference thêm Infrastructure để kiểm tra persistence. Không circular dependency.

## Chuẩn bị

.NET 10 SDK (máy khởi tạo 10.0.101), Node.js phù hợp Vite (máy hiện tại 24.15.0), SQL Server và tài khoản có quyền phù hợp. SSMS dùng để xem database, không thay thế SQL Server engine.

```powershell
dotnet --list-sdks
dotnet tool restore
dotnet restore backend/BookingCare.sln
dotnet build backend/BookingCare.sln
cd frontend
npm.cmd install
Copy-Item .env.example .env
npm.cmd run build
```

PowerShell chặn npm.ps1 thì dùng npm.cmd. Không ghi secret trong biến VITE_*. File .env local bị Git ignore; không ghi đè .env hiện có nếu đã cấu hình.

## Connection string SQL Server

Cấu hình mẫu local trong API/appsettings.json:
```text
Server=localhost;Database=BookingCareDB;Trusted_Connection=True;TrustServerCertificate=True;
```

- Default instance: Server=localhost hoặc instance/tên máy đã xác minh.
- SQL Express: ví dụ Server=localhost\SQLEXPRESS; trong JSON viết localhost\\SQLEXPRESS. Không giả định máy bạn dùng Express.
- Windows Authentication: Trusted_Connection=True; dùng quyền của tài khoản chạy backend/CLI.
- SQL Authentication: thay Trusted_Connection bằng User Id/Password; không lưu tài khoản/mật khẩu thật vào appsettings hoặc Git.

User Secrets:
```powershell
dotnet user-secrets init --project backend/BookingCare.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=BookingCareDB;User Id=<user>;Password=<password>;TrustServerCertificate=True;" --project backend/BookingCare.API
```

Hoặc environment variable trong terminal chạy CLI/API:
```powershell
$env:ConnectionStrings__DefaultConnection = "Server=<instance>;Database=BookingCareDB;User Id=<user>;Password=<password>;TrustServerCertificate=True;"
```

TrustServerCertificate=True chỉ dành cho phát triển local phù hợp. DbContext không hard-code connection, không bật sensitive logging. Connection string không bị in ra báo cáo.

## Migration và tạo database

Từ gốc workspace, sau khi xác minh đúng instance local và tên database BookingCareDB:
```powershell
dotnet tool restore
dotnet ef migrations list --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
dotnet ef database update --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
dotnet ef migrations has-pending-model-changes --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
dotnet ef migrations script --idempotent --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --output database/BookingCareDB.sql
```

EF tạo database nếu chưa có và có quyền; không chạy drop database. Không tự migrate khi API khởi động. Không chạy script/migration lên production hoặc database chưa xác định. Migrations là nguồn chuẩn, không duy trì schema SQL viết tay khác model.

Có tám migration: InitialCreate, AddMedicalProfiles, AddDoctorSchedules, AddAppointments, AddNotifications, AddReviews, AddChat, AddAuditLogs. Trong môi trường triển khai này đã áp dụng đủ tám lên BookingCareDB mới và xác nhận 19 bảng nghiệp vụ cùng ba role.

## Kiểm tra bằng SSMS

Mở SQL Server Management Studio → Database Engine → chọn đúng instance ở connection string → Windows/SQL Authentication phù hợp → Connect. Refresh Databases → BookingCareDB → Tables. Có 19 bảng nghiệp vụ và dbo.__EFMigrationsHistory. Database local hiện có thêm dbo.sysdiagrams phục vụ sơ đồ, không thuộc EF model. Kiểm tra:
```sql
SELECT DB_NAME() AS CurrentDatabase;
SELECT Id, Name, Description FROM dbo.Roles ORDER BY Id;
SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT COUNT(*) AS BusinessTables FROM sys.tables
WHERE is_ms_shipped = 0 AND name NOT IN ('__EFMigrationsHistory', 'sysdiagrams');
```

Role phải có Admin/Doctor/Patient. Xem Keys, Indexes, Constraints tại bảng tương ứng; Appointments có unique filtered TimeSlotId cho Status 0,1,2,5. Hướng dẫn sửa lỗi instance, quyền và certificate ở docs/DevelopmentGuide.md.

## Chạy ứng dụng

Terminal thứ nhất:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```

Terminal thứ hai:
```powershell
cd frontend
npm.cmd run dev
```

- Frontend: http://localhost:5173
- Swagger: http://localhost:5000/swagger
- OpenAPI: http://localhost:5000/swagger/v1/swagger.json
- Health: http://localhost:5000/api/health

Health chỉ kiểm tra API, chưa kiểm tra SQL Server. Swagger/CORS chỉ bật Development; origin cho phép http://localhost:5173. Trang chủ hiển thị Connecting to Backend..., Backend connected successfully. hoặc Cannot connect to Backend. Nếu đổi port, cập nhật launchSettings, .env và CORS cùng nhau.

## Dependency Injection và dữ liệu

Program gọi AddApplication() và AddInfrastructure(builder.Configuration). Infrastructure đăng ký SQL Server AppDbContext Scoped và timestamp interceptor Scoped. Mapping ở 19 configuration, không trong Domain. Interceptor thiết lập CreatedAt/UpdatedAt UTC, giữ ngày tạo khi sửa; không thay EditedAt/AssignedAt hoặc thực hiện audit nghiệp vụ.

Soft delete chỉ có ở Users/Doctors/Specialties/Reviews/Messages, không global query filter để bảo toàn lịch sử. NoAction bảo vệ quan hệ khi còn dependent. Các chính sách không xóa lịch hẹn, append-only, quyền sở hữu và business validation cần Application thực hiện ở giai đoạn sau.

## Kiểm thử

Hiện chỉ chạy unit/metadata/DI không cần SQL. SQL integration luôn Skip và E2E bị chặn; xem TestingGuide.md.

Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.
Các lệnh SQL/E2E tạo database riêng đã ngừng sử dụng. Xem TestingGuide.md; chỉ chạy unit/metadata/DI không mở SQL.

Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.

## Tài liệu và phạm vi

- [Thiết kế 19 bảng](docs/DatabaseDesign.md), [ERD](docs/ERD.md), [Business rules](docs/BusinessRules.md).
- [Kiến trúc](docs/Architecture.md), [hướng dẫn phát triển](docs/DevelopmentGuide.md), [lộ trình 15 giai đoạn](docs/Roadmap.md).
- [Báo cáo giai đoạn 1](docs/Phase1Report.md) là tài liệu lịch sử tại thời điểm giai đoạn 1.

Đã triển khai 17 repository và Unit of Work; đã có Authentication; chưa triển khai CRUD nghiệp vụ ngoài Authentication, đặt lịch thực tế, email/notification/chat service, SignalR, background job, audit nghiệp vụ hoặc giao diện mới. Không thêm bảng thứ 20, Identity schema, Docker hoặc các công nghệ ngoài phạm vi. Dừng tại giai đoạn 4, không tự commit/push hoặc sang giai đoạn 5.


## Repository Pattern và Unit of Work

- Hợp đồng: backend/BookingCare.Application/Interfaces/Repositories và Interfaces/Persistence/IUnitOfWork.cs.
- Triển khai: backend/BookingCare.Infrastructure/Repositories và Persistence/UnitOfWork.cs.
- Hướng dẫn: [RepositoryDesign](docs/RepositoryDesign.md), [UnitOfWorkDesign](docs/UnitOfWorkDesign.md).
- Read mặc định no-tracking; cập nhật chọn tracking:true, sửa scalar, gọi SaveChangesAsync qua UoW.
- Các specific interface không có Remove vật lý; AuditLog/AppointmentStatusHistory chỉ đọc/thêm. Generic CRUD không đăng ký open generic.
- Commit explicit yêu cầu Save trước, rollback/lỗi clear tracker và yêu cầu scope mới.
- Không tạo migration hoặc thay schema trong giai đoạn 3; frontend/HealthController giữ nguyên.



## Authentication & Authorization — giai đoạn 4

Có11 endpoint auth, JWT15 phút, refresh7 ngày/absolute session30 ngày, rotation/replay detection, reset/change password, lockout, sessions, roles/policies, CSRF, rate limiting và giao diện React tương ứng. Access token chỉ trong memory; refresh HttpOnly cookie. Không thêm bảng/migration.

**Sự cố đã xử lý theo sự cho phép của người dùng ngày 09/12/2026:** đã vô hiệu hóa đúng9 tài khoản giả và thu hồi4 refresh token; không xóa bản ghi. Test harness đã sửa và thêm guard. Xem [Phase4Incident](docs/Phase4Incident.md) và [bằng chứng sau xử lý](docs/Phase4RemediationVerification.txt).

[Hướng dẫn cấu hình/chạy đầy đủ](docs/AuthDevelopmentGuide.md) gồm JWT secret, SQL Server, SMTP, frontend URL, bootstrap Admin, Swagger, backend/frontend/E2E tests. User Secrets local đã có secret ngẫu nhiên; máy mới bắt buộc tự cấu hình, không dùng key yếu/mặc định. Không có Admin mặc định.

- [AuthenticationDesign](docs/AuthenticationDesign.md)
- [AuthorizationDesign](docs/AuthorizationDesign.md)
- [AuthAPI:11 endpoint + CSRF kỹ thuật](docs/AuthAPI.md)
- [FrontendAuthDesign](docs/FrontendAuthDesign.md)
- [Security](docs/Security.md)
- [Báo cáo và bằng chứng](docs/Phase4Report.md)

SMTP Internet chưa có credentials; E2E sử dụng SMTP collector local. Chưa MFA/IdP hoặc đánh giá production compliance y tế. User Management đã có ở giai đoạn5; các module Doctor/Specialty/Schedule/Appointment giữ nguyên phạm vi.

## User Management — giai đoạn 5

Xem [thiết kế](docs/UserManagementDesign.md), [16 API](docs/UserManagementAPI.md), [File Storage](docs/FileStorageDesign.md), [Frontend](docs/FrontendUserManagement.md) và [báo cáo kiểm chứng](docs/Phase5Report.md).

Chạy backend như phần Authentication, cấu hình JWT bằng User Secrets rồi:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```
Frontend:
```powershell
cd frontend
npm.cmd ci
npm.cmd run dev
```
Giữ .env hiện có; API base mặc định ví dụ /api, Vite proxy API và /uploads/avatars tới localhost:5000. Nếu dùng URL API tuyệt đối, resolver avatar dùng cùng API origin.

Đăng nhập → /account/profile để sửa tên/phone, chọn JPG/PNG/WEBP <=5 MiB, tải/xóa avatar. Ảnh công khai với người biết URL; không tải tài liệu nhạy cảm. FileStorageOptions trong appsettings.json cấu hình thư mục tương đối content root, mặc định wwwroot/uploads/avatars, đầu ra PNG <=512×512. Cấp quyền ghi thư mục cho identity chạy API; không commit file ảnh thật.

Admin đã tồn tại đăng nhập → /admin/users. Nếu chưa có Admin, dùng lệnh bootstrap chủ động trong [AuthDevelopmentGuide](docs/AuthDevelopmentGuide.md) với Email mới và mật khẩu riêng; không có tài khoản/mật khẩu Admin mặc định. Không tự upgrade User cũ hoặc tạo Admin mới trong API quản trị. Không dùng thông tin đăng nhập giả của E2E cho vận hành.

Trong Swagger gắn Bearer, thử GET /api/users/me, GET /api/users, GET /api/roles. Patient/Doctor gọi API quản trị phải bị 403. Thay Role/deactivate/delete thu hồi sessions; JWT cũ bị từ chối ở request tiếp theo. Xóa mềm giữ lịch sử, restore về inactive rồi activate riêng.

Kiểm thử:
Các lệnh SQL/E2E tạo database riêng đã ngừng sử dụng. Xem TestingGuide.md; chỉ chạy unit/metadata/DI không mở SQL.
Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.

E2E trên Windows, từ root sau build:
Các lệnh SQL/E2E tạo database riêng đã ngừng sử dụng. Xem TestingGuide.md; chỉ chạy unit/metadata/DI không mở SQL.
Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.

## Refactor Authentication — không bắt buộc xác minh Email

Đăng ký tạo User + Role Patient + Patient profile, trả201 và chuyển đến Login. Người dùng có thể đăng nhập ngay, không Email xác minh hoặc tự đăng nhập. Cột IsEmailVerified giữ nguyên, tài khoản mới false; không sửa giá trị tài khoản cũ. Không còn verify-email/resend-verification/VerifiedUser hoặc route /verify-email. Email chưa xác minh không chứng minh quyền sở hữu hộp thư hay danh tính thật.

SMTP chỉ phục vụ Password Recovery; cấu hình thiếu không chặn startup/Register/Login. Quên mật khẩu vẫn gửi đến Email đã đăng ký, token dùng một lần, response trung tính không khẳng định thư đã gửi. JWT, refresh rotation/replay, revoke, lockout, CSRF/CORS, role/ownership và16 API User Management giữ nguyên. Bộ lọc và trạng thái Unverified đã bỏ.

Kết quả hiện hành: Backend271/271, Frontend35/35, E2E8/8, không pending model changes. Báo cáo [AuthenticationRefactorReport](docs/AuthenticationRefactorReport.md); số test trong các báo cáo Phase4/Phase5 là bằng chứng lịch sử.

## Specialty Management — giai đoạn6

Đã triển khai23 chức năng với12 API mới; xem [thiết kế](docs/SpecialtyManagementDesign.md), [API](docs/SpecialtyManagementAPI.md), [Frontend](docs/FrontendSpecialtyManagement.md) và [báo cáo](docs/Phase6Report.md).

- Công khai: /specialties và /specialties/:slug; trang chủ lấy tối đa8 chuyên khoa từ API, không dữ liệu hard-code.
- Admin: /admin/specialties và /admin/specialties/:id. Thêm Name/Description, ảnh tùy chọn; cập nhật tên giữ nguyên Slug. Deactivate/delete bị chặn khi còn bác sĩ đủ điều kiện hoặc lịch Pending/Confirmed.
- Soft-delete giữ ảnh/history; restore về inactive, activate riêng. Không có Doctor/Appointment Management hoặc nút đặt lịch giả.

Backend/Frontend chạy như các phần trên. Đăng nhập Admin đã có, hoặc bootstrap chủ động bằng Email mới/password tự đặt theo AuthDevelopmentGuide. Không có Admin production mặc định. Public API không cần token; admin cần Bearer hợp lệ, không Email verification.

Ảnh chuyên khoa: FileStorage section trong API/appsettings.json có SpecialtyDirectory/SpecialtyPublicBasePath/SpecialtyMaxFileSizeBytes/SpecialtyAllowedExtensions/SpecialtyMaxWidth/SpecialtyMaxHeight; mặc định wwwroot/uploads/specialties,5 MiB,1200×800. Avatar512×512 giữ nguyên. Ảnh công khai; không tải dữ liệu riêng tư, không commit file ảnh. Khi Create thành công nhưng upload lỗi, chỉ thử lại upload trên Id đã tạo.

GET /api/specialties và GET /api/specialties/{slug} là public. Admin base /api/admin/specialties có GET list/detail, POST create, PUT update, DELETE soft-delete, PATCH activate/deactivate/restore, POST/DELETE image. Swagger localhost:5000/swagger có đủ12 action.

Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.


## Schedule Management — giai đoạn 8

Doctor: /doctor/schedules → tạo lịch một ngày hoặc nhiều ngày, chọn các khoảng giờ và xem trước TimeSlot. Trong chi tiết lịch có sửa ghi chú, thêm giờ, khóa/mở khóa, xóa slot chưa từng được sử dụng và đổi trạng thái lịch. Admin: /admin/schedules để lọc và quản lý lịch của các bác sĩ. Public: /doctors/:id → Lịch khám → chọn ngày xem giờ trống, chưa có đặt lịch.

Mỗi TimeSlot30phút, giờ mặc định06:00–22:00 tại Việt Nam, tạo trong90ngày tới, batch tối đa31ngày. Một request batch là toàn bộ hoặc không có ngày nào được tạo. Lỗi409 yêu cầu xem thông báo và tải lại, không tự gửi lại thay đổi.

[Thiết kế](docs/ScheduleManagementDesign.md), [26 API và payload](docs/ScheduleManagementAPI.md), [frontend](docs/FrontendScheduleManagement.md), [báo cáo và hướng dẫn kiểm tra](docs/Phase8Report.md). Không cần migration mới. Khởi động lại backend hiện có để nạp mã mới; giữ nguyên cổng5000/5173, .env và SQL connection hiện tại.

Unit-only không tạo database:
```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
```
Bộ mặc định135case (115unit +20metadata/DI) và frontend66case đã đạt. Các luồng ghi/concurrency SQL chưa được kiểm chứng, không chạy test SQL/E2E tạoDB. Không tự tạo tài khoản hoặc dữ liệu giả trong BookingCareDB. Không chuyển sang giai đoạn9.


## Appointment Management — giai đoạn 9

Public /doctors/:id: chọn chuyên khoa/ngày/giờ → Patient login → /booking/:doctorId. Ba bước chọn lịch, thông tin bệnh nhân/lý do và review giá; chỉ gửi ở bước cuối. Tạo thành công có mã lịch và trạng thái Chờ xác nhận. Patient cần có họ tên, phone hợp lệ, DOB và Gender; không bắt avatar/address/email verification.

Patient /patient/appointments xem lịch, hủy hoặc đổi lịch Confirmed theo hạn mặc định2giờ. Doctor /doctor/appointments xác nhận/từ chối/hủy; sau EndTime mới Complete/NoShow. Admin /admin/appointments lọc và xử lý lịch theo state machine, không đặt hộ hoặc xóa. Đổi lịch giữ bản cũ Rescheduled và tạo bản mới Pending với giá hiện hành đã xác nhận.

[23 API, payload và lỗi](docs/AppointmentManagementAPI.md) · [Thiết kế](docs/AppointmentManagementDesign.md) · [Frontend](docs/FrontendAppointmentManagement.md) · [Báo cáo](docs/Phase9Report.md). Chạy backend/frontend theo hướng dẫn hiện có, giữ connection/.env, không cần migration mới. Khởi động lại backend cũ để nạp code mới.

Backend239/239 trong bộ an toàn (219unit+20metadata/DI), frontend87/87, build/lint thành công. Không tạo database test và không ghi dữ liệu thử trên BookingCareDB; SQL concurrency/rollback/unique và fullstack ghi vẫn Not Verified. Mọi thử nghiệm ghi thủ công cần dữ liệu được người dùng cho phép. Không tự chuyển giai đoạn10.
## Notification Management — giai đoạn 10

Đã triển khai32 chức năng,5 REST API, Hub /hubs/notifications và hai worker. Bell ở Header, danh sách /notifications chung cho Patient/Doctor/Admin; có bộ lọc, phân trang, đọc tất cả và toast. Lịch hẹn phát draft cùng transaction; Confirmed lên reminder24h/2h; SignalR chỉ gửi ID để client đọc REST lại.

**Mặc định Notification:EnableHostedWorkers=false và EnableEmailNotifications=false.** Muốn xử lý thông báo trên dữ liệu được phép, bật worker rõ ràng và chỉ chạy một backend instance. Email cần opt-in riêng, recipient allow-list được phép và SMTP an toàn; không tự gửi đến mọi email trong DB. Không cần migration, giữ cổng5000/5173 và connection/.env.

[Thiết kế](docs/NotificationManagementDesign.md) · [5 API](docs/NotificationManagementAPI.md) · [SignalR](docs/SignalRDesign.md) · [Workers](docs/BackgroundServicesDesign.md) · [Email](docs/EmailNotificationDesign.md) · [Frontend](docs/FrontendNotificationManagement.md) · [Báo cáo A–P](docs/Phase10Report.md).

Kết quả cuối xem Phase10Report.md/Phase10Verification.txt. Không tạo DB test, không bật workers hay gửi SMTP thật để kiểm tra. SQL writes/concurrency, SignalR authenticated và fullstack thật còn chưa kiểm chứng. Các số test/điểm dừng ở mục giai đoạn cũ là lịch sử; hiện dừng ở giai đoạn10, chưa triển khai11.
## Review & Rating — giai đoạn11

Đã triển khai50chức năng/20REST API: Patient đánh giá lịch Completed của mình, sửa/xóa mềm/đánh giá lại; Admin kiểm duyệt; Doctor phản hồi; Guest xem review ẩn danh và rating. Các route /patient/reviews, /doctor/reviews, /admin/reviews đã có menu, list/filter/page/detail. /doctors thêm sort Điểm đánh giá/Số lượng đánh giá; DoctorCard dùng average/total từ API, không query/card.

Patient: mở lịch Completed được phép -> Đánh giá -> chọn1–5sao -> optionalcomment -> Pending. Admin xem đúng nội dung/version rồi approve/reject/hide/publish; không tự kiểm duyệt review của mình hoặc dành cho Doctor mình. Doctor chỉ phản hồi review Published thuộc mình. Patient sửa Published về Pending và resetreply; restore Hidden vẫn Hidden. Public luôn Bệnh nhân ẩn danh, không Patient/AppointmentId/PHI.

[Thiết kế](docs/ReviewManagementDesign.md) · [20API, version và lỗi](docs/ReviewManagementAPI.md) · [Rating/LINQ](docs/RatingDesign.md) · [Frontend](docs/FrontendReviewManagement.md) · [Báo cáo A–P](docs/Phase11Report.md).

Chạy backend5000/frontend5173 theo lệnh hiện có, giữ .env/connection, không migration. Notification worker/email tiếp tụcOFF; Review CRUD/rating không cần bật worker. Muốn nhận notice cần worker được phép trên dữ liệu được phép; không gửi emailReview.

Kiểm thử an toàn: dotnet test backend/BookingCare.Tests --no-build -c Release (filter default unit/metadata/DI); frontend npm.cmd test/build/lint. Backend425/425, frontend151/151, build/lint đạt. SQL writes/constraint/aggregate có dữ liệu/concurrency và fullstack thật chưa kiểm chứng; không tạoDBtest. Các điểm dừng10trong báo cáo trước là lịch sử, hiện dừng ở11, chưa triển khai12.

## Chat — giai đoạn 12 (tiến độ hiện tại)

Đã triển khai mã nguồn 50 chức năng, 18 REST API và ChatHub cho Patient/Doctor của cùng Appointment. Có gửi text/ảnh/tài liệu riêng tư, reply/sửa/thu hồi, cursor history, unread/read receipt, archive/mute, presence/typing và reconnect. Mở Chat từ chi tiết lịch hẹn hoặc /chat. Admin đơn lẻ không có quyền xem nội dung.

Ảnh tối đa5MB, TXT/DOCX/XLSX tối đa10MB với validation nghiêm ngặt. PDF và Office phức tạp bị từ chối; không tuyên bố có antivirus. File nằm ngoài wwwroot, tải qua API có quyền. Notification worker/email tiếp tục tắt.

Kiểm chứng an toàn: backend524/524, frontend189/189, build/lint đạt; model/migration không đổi, không tạo DB test. Preview chỉ mock API/Hub; SQL writes/concurrency, SignalR đăng nhập, file IO/bảo mật thực và fullstack còn chưa kiểm chứng.

[Thiết kế](docs/ChatManagementDesign.md) · [18API](docs/ChatManagementAPI.md) · [SignalR](docs/ChatSignalRDesign.md) · [File](docs/ChatFileStorageDesign.md) · [Concurrency](docs/ChatConcurrencyDesign.md) · [Frontend](docs/FrontendChatManagement.md) · [Báo cáo A–R và 22 luồng manual](docs/Phase12Report.md).

Các điểm dừng ở mục giai đoạn trước là lịch sử. Hiện dừng sau giai đoạn12; chưa triển khai13 Audit Log.


## Audit Log — giai đoạn 13, tiến độ hiện tại

Đã triển khai Audit Log với hai API chỉ đọc dành cho Admin và trang /admin/audit-logs: tìm theo người thực hiện/hoạt động, lọc đối tượng/ngày/kết quả/CorrelationId, phân trang và xem thay đổi trước/sau. Không có sửa/xóa/export audit.

Audit thành công được lưu cùng transaction nghiệp vụ; failure được chọn dùng context độc lập sau rollback. Chỉ lưu metadata/allowlist, không mật khẩu/token/nội dung y tế/Chat/Review. Dùng bảng có sẵn, không migration mới. Audit mặc định bật; Notification worker/email vẫn tắt.

Kiểm thử an toàn: backend633/633, frontend215/215, build/lint đạt. SQL metadata đã đọc; ghi/rollback/identity/concurrency SQL và fullstack thực chưa kiểm chứng. Chỉ preview mock, không dữ liệu thử trên database chính.

[Tổng quan](docs/AuditLogManagementDesign.md) · [Hai API](docs/AuditLogAPI.md) · [Interceptor/transaction](docs/AuditInterceptorDesign.md) · [Bảo mật](docs/AuditSecurityDesign.md) · [Frontend](docs/FrontendAuditLogManagement.md) · [Báo cáo A–Q](docs/Phase13Report.md).

Chạy backend và frontend theo hướng dẫn hiện có. Admin dùng menu Nhật ký hoạt động; nút Xem hoạt động cùng Request áp dụng CorrelationId. Không tự đăng nhập/tạo dữ liệu để smoke khi chưa xác định dữ liệu được phép. Hiện dừng ở13, chưa triển khai14.


## Dashboard & Statistics — giai đoạn 14

Các trang /admin, /doctor và /patient đã có Dashboard thật từ API: lọc ngày khám, trạng thái, xu hướng ngày/tháng, top10chuyên khoa và top5lịch sắp tới. Admin có current counts toàn hệ thống; Doctor/Patient chỉ xem dữ liệu hồ sơ của mình. Có biểu đồ và bảng số liệu, preset7/30/90ngày, refresh và link quản lý.

Ba GET mới: /api/admin/dashboard, /api/doctor/dashboard, /api/patient/dashboard. Không schema/migration hoặc dữ liệu mẫu mới; không coi phí khám là doanh thu đã thu.

Bộ safe: backend670/670, frontend232/232, build/lint đạt. Chưa kiểm chứng aggregate có dữ liệu thật hoặc fullstack có đăng nhập. [Thiết kế](docs/DashboardStatisticsDesign.md) · [API](docs/DashboardAPI.md) · [Frontend](docs/FrontendDashboard.md) · [Báo cáo](docs/Phase14Report.md).

Phạm vi dựa trên kiến trúc hiện có vì chưa có prompt chi tiết riêng giai đoạn14. Hiện dừng14, chưa15.
