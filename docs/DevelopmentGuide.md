> Quy tắc kiểm thử hiện hành: [TestingGuide.md](TestingGuide.md) thay thế các hướng dẫn SQL/E2E cũ; không tạo database test hoặc chạy test ghi dữ liệu lên BookingCareDB.

# Hướng dẫn phát triển BookingCare

## Quy ước mã nguồn

Backend .NET 10, Nullable bật. Class/interface/method/property PascalCase; interface bắt đầu I; biến/parameter camelCase; private field _camelCase. I/O async/await, tên method bất đồng bộ có Async. Controller chỉ xử lý HTTP; không truy cập database từ controller. Constructor injection, không Service Locator trong nghiệp vụ.

Frontend giữ JavaScript .js/.jsx, functional component, PascalCase cho component, camelCase cho biến/function, hook bắt đầu use. API call đặt ở services, dùng Fetch và VITE_API_BASE_URL. Không đặt secret vào VITE_*. App.jsx ghép routing. Giai đoạn4 đã có AuthContext/ProtectedRoute cho auth; không thêm business routes ngoài phạm vi.

Giữ chiều project reference, đặt tên có nghĩa và comment chỗ cần giải thích. Không tạo abstraction khi chưa có nhu cầu. Không tự commit/push. .gitignore loại bin/obj/node_modules/dist/TestResults/.env/*.user/*.suo.

## Thêm entity và configuration

1. Chỉ khi có yêu cầu thuộc phạm vi đã duyệt, tạo POCO trong Domain/Entities; không Data Annotation EF/SQL Server.
2. Chọn BaseEntity/AuditableEntity/SoftDeletableEntity khi đúng cột. Join composite key không có Id. Không thêm UpdatedAt cho append-only hoặc Message.
3. Tạo IEntityTypeConfiguration<T> riêng trong Infrastructure/Data/Configurations. Cấu hình table, key, type, length, required, decimal, index/filter, check và NoAction rõ ràng.
4. Khai báo navigation cả hai phía và FK tường minh, tránh shadow property. Các enum có số cố định và check constraint.
5. Thêm DbSet vào AppDbContext. ApplyConfigurationsFromAssembly tự nạp configuration.
6. Xem lại truy vấn lịch sử trước khi cân nhắc query filter. Hiện không dùng global filter.
7. Thêm integration test cho constraint mới trên SQL Server thật; cập nhật DatabaseDesign/ERD/BusinessRules.

Không thêm bảng thứ 20 nếu chưa có yêu cầu.

## Công cụ và migration

Chạy tại gốc workspace:
```powershell
dotnet tool restore
dotnet restore backend/BookingCare.sln
dotnet build backend/BookingCare.sln
dotnet ef --version
```

Local manifest khóa dotnet-ef 10.0.15 tương thích package EF 10.0.15. Startup API có EF Design private; không cần Microsoft.EntityFrameworkCore.Tools cho CLI.

Tạo migration mới:
```powershell
dotnet ef migrations add <MigrationName> --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --output-dir Migrations
dotnet build backend/BookingCare.sln
dotnet ef migrations has-pending-model-changes --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --no-build
dotnet ef migrations script --idempotent --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --output database/BookingCareDB.sql
```

Sau migrations add, phải build lại trước khi kiểm tra snapshot bằng --no-build; assembly cũ chưa chứa snapshot vừa sinh có thể báo pending sai.

Kiểm tra Up/Down, Designer, Snapshot và SQL trước khi áp dụng. Không tạo toàn bộ model rồi sinh migration rỗng; tám migration hiện có được tạo tăng dần theo nhóm. Không xóa/sửa migration đã áp dụng hoặc giả lập snapshot.

## Cấu hình và áp dụng

Đọc README để cấu hình ConnectionStrings:DefaultConnection qua appsettings local, User Secrets hoặc environment variable. Xác nhận đúng instance và database BookingCareDB, không chạy trên production/đích không rõ.
```powershell
dotnet ef migrations list --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
dotnet ef database update --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
```

CLI có thể tạo database khi tài khoản có quyền. Không tự migrate khi API khởi động. Không drop database.

Nếu dùng Visual Studio Package Manager Console, chỉ cài Tools khi cần:
```powershell
Install-Package Microsoft.EntityFrameworkCore.Tools -Version 10.0.15 -ProjectName BookingCare.Infrastructure
Update-Database -Project BookingCare.Infrastructure -StartupProject BookingCare.API
```
Tools chưa được thêm vào dự án vì hiện dùng CLI.

## Integration test SQL Server

Hiện chỉ chạy unit/metadata/DI không cần SQL. SQL integration luôn Skip và E2E bị chặn; xem TestingGuide.md.
Các lệnh SQL/E2E tạo database riêng đã ngừng sử dụng. Xem TestingGuide.md; chỉ chạy unit/metadata/DI không mở SQL.

Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.

Hiện chỉ chạy unit/metadata/DI không cần SQL. SQL integration luôn Skip và E2E bị chặn; xem TestingGuide.md.

## Kiểm tra ứng dụng

```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```

GET http://localhost:5000/api/health chỉ kiểm tra Web API, không xác nhận database. Swagger /swagger chỉ bật Development. Frontend: cd frontend, npm.cmd run dev; build/lint: npm.cmd run build, npm.cmd run lint. Nếu đổi port, sửa launchSettings, .env và CORS đồng bộ.

## SSMS và lỗi kết nối

Mở SQL Server Management Studio từ Start, chọn Database Engine và instance đúng với connection string. SQL mặc định thường localhost; Express có thể localhost\SQLEXPRESS nhưng phải xác minh, không tự suy đoán. Dùng Windows Authentication hoặc SQL Authentication theo cấu hình máy. Trong thiết lập kết nối local có thể cần Trust server certificate.

Mở Databases → Refresh → BookingCareDB → Tables. Có 19 bảng nghiệp vụ và dbo.__EFMigrationsHistory. Xem Keys, Indexes, Constraints tại từng bảng. SELECT Id,Name FROM dbo.Roles phải có ba role.

Hiện chỉ chạy unit/metadata/DI không cần SQL. SQL integration luôn Skip và E2E bị chặn; xem TestingGuide.md.


## Repository mới và hợp đồng ghi

1. Tạo interface ở Application/Interfaces/Repositories, chỉ các khả năng thực tế cần dùng. Không public IQueryable, DbContext/DbSet hay kiểu EF.
2. Single key dùng BaseEntity<int/long>; join composite dùng phương thức riêng nhận UserRole/DoctorSpecialty/ConversationMember.
3. Implementation Infrastructure nhận AppDbContext qua constructor. Tái sử dụng ReadRepository, EntityRepository hoặc AppendRepository theo quyền dữ liệu. Không ép append-only thừa kế CRUD.
4. Lọc trước khi thực thi; dùng Expression<Func<TEntity,bool>>, không Compile/AsEnumerable. Navigation/projection phải có mục đích cụ thể.
5. Dữ liệu lớn dùng PaginationParams (size <=100) hoặc Message cursor, không GetAll. Sắp xếp có Id tie-breaker, whitelist sort.
6. Với read model record, sort/page entity trước Select; không OrderBy trên property của record constructor khiến EF không dịch SQL.
7. Mặc định no-tracking. Cập nhật nên query tracking:true, sửa field và gọi UoW. Detached Update bắt buộc scalar expression, không new context hoặc update graph.
8. Đăng ký AddScoped specific interface/implementation trong AddInfrastructure. Không open generic CRUD làm lộ Remove cho dữ liệu cần giữ lịch sử.
9. Test SQL translation, visibility, pagination, cancellation và shared context. Không thay Domain/configuration/migration cho query model.

## Dùng Unit of Work

Service tương lai inject riêng repository cần thiết và IUnitOfWork. Một SaveChangesAsync thường không cần explicit transaction. Khi cần nhiều lần Save trong cùng giao dịch: Begin → thao tác repository → Save → Commit. Commit không tự Save và báo lỗi nếu còn pending changes.

Khi rollback/lỗi I/O, UoW clear tracker, cleanup bất chấp request token đã hủy, từ chối tái sử dụng; kết thúc scope và dùng scope mới. Không reattach entity có identity/state từ transaction đã rollback một cách máy móc. Nếu cleanup cũng lỗi, giữ lỗi gốc và kiểm tra Exception.Data["UnitOfWork.CleanupFailure"].

Dùng async DI scope để giải phóng IAsyncDisposable; UoW không dispose DbContext. Xem UnitOfWorkDesign.md để xử lý lỗi validation trước commit, lỗi kết nối có kết quả chưa xác định và isolation.

## Bộ test giai đoạn 3

- UnitTests/Pagination: tham số, overflow và metadata.
- IntegrationTests/Repositories: generic, 17 specific, safe projection, visibility, cursor và aggregate.
- IntegrationTests/Persistence: save nhiều repository, commit/rollback, pending, nested transaction, cancellation, concurrency và fault injection cleanup.
- IntegrationTests/DependencyInjection: resolve 17 specific, lifetime, shared/different scopes, generic registration an toàn, không EF/IQueryable trong contract.

Hướng dẫn test SQL/E2E cũ đã được thay thế bởi chính sách không tạo database tại docs/TestingGuide.md.


## Authentication giai đoạn4

Xem [AuthDevelopmentGuide.md](AuthDevelopmentGuide.md) để cấu hình JWT secret/SMTP/SQL/Frontend, bootstrap Admin chủ động, CSRF trong Swagger và chạy test có database guard. Không tạo migration mới. Không chạy E2E vào BookingCareDB; giữ --require-test-database. Test host phải thay DbContext tường minh và kiểm tra database sau resolve, không chỉ override config sau khi AddInfrastructure đã capture connection.

Đọc [Phase4Incident.md](Phase4Incident.md):người dùng đã cho phép xử lý ngày09/12/2026;9 tài khoản giả đã bị vô hiệu hóa và4 refresh token đã thu hồi, không xóa bản ghi. Xem Phase4RemediationVerification.txt. Backend220/220, frontend21/21, Chromium6/6 được ghi tại Phase4Report; không suy ra production compliance hoặc Internet SMTP delivery.

## User Management giai đoạn 5

Xem README mục User Management, UserManagementDesign.md, UserManagementAPI.md, FrontendUserManagement.md và FileStorageDesign.md. Thêm SkiaSharp4.159.0, không đổi .NET/EF/React. FileStorage đăng ký singleton tại Infrastructure (không phụ thuộc scoped); User/Role/Guard scoped tại Application; AppDbContext/UoW/repository cùng scope.

Kết quả hiện tại: backend270/270 (227 SQL thực), frontend34/34, E2E8/8; build Debug/Release, frontend build và lint sạch. SQL test guard giữ nguyên, không dùng BookingCareDB chính. E2E script trong scripts/ tạo DB GUID riêng và không drop. Các tài liệu giai đoạn trước giữ làm bằng chứng lịch sử, số test hiện hành tại Phase5Report/Phase5Verification.


## Bàn giao giai đoạn 7

Xem [Phase7Report](Phase7Report.md) để chạy backend/frontend và kiểm tra thủ công Doctor/Patient. Không cần thêm migration. Theo yêu cầu người dùng ở lượt hoàn tất, không chạy lại integration/E2E tạo database riêng và không thay bằng database chính. Build Release và build/lint frontend đã đạt; kết quả test trước đó và một SQL timeout Release được lưu minh bạch trong [Phase7Verification](Phase7Verification.txt).


## Giai đoạn 8

Xem Phase8Report.md và ScheduleManagementAPI.md. Giữ cấu hình ứng dụng hiện có, không migration mới. Các giới hạn trong appsettings.json:Schedule được validate lúc startup, duration30phút cố định. Dùng tài khoản do người dùng quản lý để thử chức năng; chỉ ghi dữ liệu khi được cho phép.

Bộ kiểm thử mặc định135case không mở SQL; unit-only115case và frontend66case. SQL integration/E2E ghi vẫn bị chặn. scripts/Preview-ScheduleUI.mjs chỉ preview mock mọi /api bằng browser có sẵn, không tạo DB; không coi là fullstackSQL. Không dùng mock/tracker để kết luận constraint, rollback hoặc concurrency thực tế.


## Bàn giao Appointment — giai đoạn 9

Xem Phase9Report.md và AppointmentManagementAPI.md. Không migration mới; giữ BookingCareDB và .env hiện tại. Appointment options là deadline/prefix, timezone/horizon dùng Schedule. Backend239case an toàn gồm219unit và20metadata/DI; frontend87case. SQL integration/E2E ghi tiếp tục bị chặn.

scripts/Preview-AppointmentUI.mjs chỉ dùng browser có sẵn và intercept mọi /api bằng mock; không cài browser/seed data/mở SQL. Kết quả này không chứng minh concurrency, unique filtered constraints, RowVersion SQL, rollback/reschedule atomicity hoặc fullstack ghi. Chuẩn bị các luồng thủ công trong Phase9Report để người dùng thử với dữ liệu được cho phép. Không tự tạo Admin/Doctor hoặc chuyển giai đoạn10.
## Chạy module Notification an toàn

Giữ lệnh backend5000/frontend5173 hiện có. Notification section ở backend/BookingCare.API/appsettings.json; Vite /hubs proxy có ws:true. .env giữ nguyên VITE_API_BASE_URL. Hub URL suy ra từ API URL bỏ /api.

Mặc định EnableHostedWorkers=false và EnableEmailNotifications=false. API smoke phải giữ cả hai off. Không khởi chạy worker/main-data writes/SMTP để test nếu chưa có dữ liệu và recipient được cho phép. Bật worker khi vận hành được phép và chỉ một backend instance; email bật riêng với allow-list/SMTP. ReminderHours postconfigure thay mảng binding để tránh binder append default24/2. Không cần migration mới.

Xem Phase10Report.md mụcN để kiểm tra thủ công; scripts/Preview-NotificationUI.mjs là UI-only mock toàn bộ API/Hub, dùng browser đã có. Không dùng test:e2e hoặc launcher cũ bị chặn.
## Sử dụng Review — giai đoạn11

Không cần migration/package mới. Restart backend hiện có để nạp20endpoint và DTO doctorAvg/total. Giữ ports5000/5173, .env/SQL. Worker/emailNotification mặc địnhfalse; Review CRUD/summary hoạt động không cần worker, notification drafts chờ worker được phép.

Patient /patient/appointments/:id Completed -> Review; /patient/reviews; Doctor /doctor/reviews; Admin /admin/reviews; Guest /doctors/:id và sort rating/reviewCount tại /doctors. POST create201/restore200; DELETE X-Expected-Version; stale409 cần xem lại nội dung. Không tự tạo/ép Completed, không chỉnhclock, không SMTP thật.

Các flow/command/unit/preview mock ở Phase11Report.md mụcN; chỉ testghi với dữ liệu được phép. Không chuyển Chat giai đoạn12.

## Phát triển Chat — giai đoạn 12

Cổng backend/frontend giữ cấu hình hiện có (launchSettings.json, vite.config.js/.env tương ứng). Chạy backend launchprofilehttp, frontend npm.cmd run dev. Không tự migration/seed; 19bảng/8migration đã đủ Chat. Cấu hình Chat tại backend/BookingCare.API/appsettings.json; bind/validate startup ChatOptions và private root. Notification EnableHostedWorkers/EnableEmailNotifications tiếp tụcfalse.

Patient/Doctor vào Appointment detail, eligibility là readonly, click mới tạo/mở Chat. /chat dùng REST khi Hub mất kết nối, có nút đồng bộ; pending là RAM và mất khi rời conversation/logout. PDF/Office phức tạp không hỗ trợ, không expose storage bằng static middleware. Không log content/file path/JWT, không dùng JWT queryREST/img.

An toàn mặc định: dotnet build/test Release theo TestingGuide; frontend npm.cmd test/build/lint. Nếu preview UI, node scripts/Preview-ChatUI.mjs mock mọi API/hub/auth. Xem ChatManagementAPI.md và Phase12Report.md để phân biệt kết quả fake với fullstack. Chưa triển khai Audit Log.


## Phát triển Audit — giai đoạn 13

Audit mặc định bật trong appsettings, không migration/seed; các thao tác auth/mutation và một số denied request có thể ghi AuditLogs. Dùng account Admin hiện có và dữ liệu được phép để xem /admin/audit-logs; không tạo account thử hoặc brute-force login để test.

Run backend launchprofilehttp5000, frontend Vite5173. Audit có hai GET Admin, filter/page server, detail theo click và Correlation filter. Tên actor là hiện tại, StatusCode null khác kết quả nghiệp vụ, JSON nhạy cảm đã được lọc.

Nếu cần smoke chỉ đọc trên mainDB, đặt Audit__Enabled=false riêng terminal/tiến trình kiểm tra, worker/emailfalse, báo rõ audit persistence không được kiểm chứng; không đổi mặc định source hoặc bỏ interceptor để che lỗi. Không thực hiện thay đổi dữ liệu với audit tắt như một cách vượt bảo đảm. Xem AuditLogAPI.md/Phase13Report.md.

Kiểm thử: dotnet test backend/BookingCare.Tests --no-build -c Release; frontend npm.cmd test/build/lint. Không chạy SQLintegration/E2E cũ. Dừng13, chưa Dashboard & Statistics.


## Dashboard — giai đoạn 14

Giữ backend5000/frontend5173. Account của từng role mở /admin, /doctor hoặc /patient. Dữ liệu từ ba GET Dashboard, lọc theo ngày khám, Apply/presets, daily/monthly và table alternative. Doctor/Patient cần profile của chính account, không có selector xem người khác.

Khi data0 hiển thị empty state, không seed/demo tự động. Không chạy login hoặc deniedAdminGET với Audit bật như smoke chỉ đọc. Defaultaudittrue và worker/emailfalse giữ nguyên. Backend/frontend safe checks theo TestingGuide; không migration/package mới. Xem DashboardAPI.md/Phase14Report.md, chưa giai đoạn15.
