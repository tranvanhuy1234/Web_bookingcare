# Chiến lược kiểm thử bắt buộc — toàn bộ BookingCare

Áp dụng từ thời điểm điều chỉnh này cho dự án hiện tại và mọi giai đoạn tiếp theo, gồm giai đoạn 8–15. Tài liệu này thay thế các lệnh SQL/E2E tạo database trong hướng dẫn và báo cáo lịch sử.

## Không tạo database kiểm thử

Không tạo database riêng, database GUID, bản sao/backup cho test, SQL Server container hoặc SQLite file. Không chạy migration, EnsureCreated/EnsureDeleted, reset/drop, dọn bảng hoặc test ghi dữ liệu trên BookingCareDB. Giữ nguyên connection string ứng dụng, schema 19 bảng và dữ liệu. Không tự cài browser/framework/package mới.

SqlServerFact/SqlServerTheory luôn Skip, không phụ thuộc biến môi trường. SqlServerFixture không mở kết nối, không tạo/migrate database; CreateContext từ chối nếu gọi trực tiếp. Giữ nguyên nguồn SQL tests để tham khảo; muốn sử dụng lại phải có chỉ dẫn mới của người dùng và thiết kế môi trường phù hợp, không bật lại bằng env.

Start-UserManagementE2E.ps1 dừng trước mọi tác dụng phụ. Playwright config dừng trước chạy test hoặc khởi động browser; nguồn E2E giữ lại. Stop script vẫn có thể dừng đúng tiến trình E2E cũ được ghi nhận, không xóa database.

## Backend không cần SQL

Từ root:
```powershell
dotnet restore backend/BookingCare.sln
dotnet build backend/BookingCare.sln --no-restore -c Release
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
dotnet test backend/BookingCare.Tests --no-build -c Release
dotnet ef migrations has-pending-model-changes --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --no-build --configuration Release
```

Default.runsettings được csproj tham chiếu: mặc định chỉ UnitTests + DatabaseModelTests + DependencyInjection tests. Hai nhóm cuối chỉ tạo EF metadata/resolve DI, không mở SQL, không tạo database mang tên ModelOnly hoặc DiModelOnly. Các số giai đoạn9 (219unit/239default) là lịch sử; số mới nhất giai đoạn10 xem Phase10Report.md. SQL tests luôn Skip ngay cả khi bỏ filter hoặc còn env cũ.

Ưu tiên Fake/Mock qua repository, IUnitOfWork, current-user và thời gian hiện có khi bổ sung business tests. Không thêm pattern/framework không cần thiết. Giai đoạn 8 có TimeSlotGenerator; giai đoạn9 bổ sung Appointment policy/validator/service/code generator và các tests fake/TimeProvider/metadata không cần database.

## Frontend

```powershell
cd frontend
npm.cmd run build
npm.cmd run lint
npm.cmd test
npm.cmd run dev
```

Vitest chỉ chạy src/**/*.test.{js,jsx}, không e2e; API được mock trong component tests. Không chạy script E2E cũ, không tải browser mới. Kiểm tra giao diện thủ công ở URL Vite in ra: router, validation, loading/error/empty, lọc/phân trang và API integration.

## Swagger và dữ liệu hiện tại

Chạy API bằng cấu hình hiện có:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```

Mở http://localhost:5000/swagger. Ưu tiên GET public Doctor/Specialty và GET hồ sơ với phiên đã được người dùng cấp. Không tự tạo tài khoản hoặc login hàng loạt; thao tác login cũng có thể thay đổi session/lockout. Kiểm tra 401 khi không token và 403 với phiên có role không phù hợp. Chỉ thử POST/PUT/PATCH/DELETE và quy trình auth có ghi dữ liệu khi người dùng cho phép chính xác dữ liệu thử nghiệm. Không đặt connection string test sang BookingCareDB.

## Giới hạn bằng chứng

Unit/metadata/DI tests không chứng minh transaction, rollback SQL, unique/check/FK constraint, RowVersion, race condition hoặc concurrency SQL Server thực tế. SQL integration và E2E không chạy phải báo là không chạy/Skipped, không Passed. Kết quả cũ là bằng chứng lịch sử, không phải kết quả sau thay đổi mới.

## Dung lượng và dọn dẹp

Xem TestingStrategyReport.md và TestingDatabaseInventory.txt. Không tự xóa database, backup, source, migration, node_modules hoặc dữ liệu. Chỉ đề xuất dọn bin/obj/dist/log/artifact sau khi phân biệt dữ liệu; TestResults có cả MDF/LDF của SQL Server, không được xóa thư mục này như cache. Mọi việc xóa database phải chờ xác nhận chính xác từng tên, kiểm tra tiến trình/phiên đang dùng và quyền sở hữu trước.
## Giai đoạn10 — kiểm thử thông báo

Notification unit tests nằm trong UnitTests/Notifications: recipient matrix/template/dedup/reminder/service/dispatch/email/realtime middleware và fake hub/session. Có SQL ToQueryString/metadata nhưng không mở connection. Bổ sung default-worker-off test không cho tạo scope. Backend default vẫn chỉ unit/metadata/DI, không SQL integration.

Frontend tests mock notificationService/HubConnectionBuilder, kiểm tra bigint strings/count/lifecycle/StrictMode/old account response/reconnect/bell/filters/center; Preview-NotificationUI.mjs mock toàn bộ API/Hub và auth. Không lấy mock preview làm bằng chứng SMTP/SignalR/fullstack thật.

API smoke với Notification__EnableHostedWorkers=false và Notification__EnableEmailNotifications=false; không login/tạo user/lịch/notification. PATCH chưa JWT trả401 trước service, không ghi. Không bật worker khi đo metadata/read-only.

Chỉ thêm @microsoft/signalr10.0.11 theo yêu cầu giai đoạn10, không nâng tool/browser/framework khác. Không chạy npm ci/restore để tải lại toàn bộ không cần thiết. Những lượt build/test lỗi trong lúc phát triển được sửa và chạy lại; chỉ lượt final pass trong Phase10Verification.txt là kết quả bàn giao.
## Giai đoạn11 — Review & Rating

Chỉ unit/fake/metadata/DI; backend425default=405namespaceUnitTests+20metadata/DI, trong đó108case Review mới (bao querytranslation/metadata không mở SQL). Frontend151/18files,32case Review mới. Không thay guardSQL/E2E, không thêm traitCategory giả; dùng filter FullyQualifiedName như trên.

Metadata ToQueryString AVG/COUNT/GROUPBY/scoping/order-before-page không chứng minh aggregate có dữ liệu hoặc concurrencySQL. Public GET doctor rating/reviewCount ASC/DESC đã chạy với0Doctor/0Review; không suy ra đúng tie-break/dataset thực tế.18Reviewprivate endpoint chưaJWT401 và2publicmissingdoctor404; không login/authwrites.

Preview-ReviewUI.mjs chặn toàn bộ API/Hub/auth bằng mock, Chromium đã có. Flow create/approve/anonymous/reply/editPending là UI-only, không fullstackSQL. Không ép Completed bằng SQL hoặc đổi clock hệ thống; TimeProvider fake chỉ unit. Review workers/emailOFF khi hostsmoke, không SMTP.

Báo cáo Phase11Report.md/Phase11Verification.txt phân biệt Not Run/Not Verified. Nếu muốn concurrent HTTP/SQLwrites cần lịch/tài khoản được phép; không tự tạoDB hay dữ liệu để kiểm chứng. Không gọi npm test:e2e.

## Giai đoạn 12 — kết quả và kiểm thử Chat

Safe default hiện tại524/524 backend, gồm99case Chat mới; frontend189/189 trong23files (38case mới), build/lint đạt. Backend Chat unit/fake/metadata/DI không mở SQL; ảnh8x8/ZIP/XML/stream ở RAM, path validation không tạo thư mục; IO storage và SignalR sender dùng fake. ToQueryString chỉ xác nhận translation, không constraint/concurrency thực.

scripts/Preview-ChatUI.mjs chặn toàn bộ API/auth/Hub, chỉ dùng Chromium đã cài; không chạy launcher E2E bị guard hoặc tải browser. Preview đạt send/mute/archive/bigint/mobile/desktop, không đồng nghĩa authenticated SignalR/fullstack. Worker/emailfalse, không gửi SMTP hay tạo dữ liệu/chat/tài khoản thật.

Các22luồng manual có ghi được liệt kê rõ là chưa chạy trong Phase12Report.md. Chỉ chạy khi người dùng cho phép dữ liệu/recipient cụ thể; vẫn không tự tạo DBtest, reset, migration hoặc đổi clock. Không xóa private storage/orphan chưa rõ kết quả commit. Chi tiết bằng chứng Phase12Verification.txt. Dừng12, chưa13.


## Giai đoạn 13 — Audit Log

Bộ safe hiện tại: backend633/633 (613UnitTests +20metadata/DI), trong đó109case Auditing; frontend215/215 trong25files,26case Audit mới. Build Release và frontend build/lint đạt. SqlServerFact/Theory vẫn always-Skip và fixture không mở DB; default filter loại SQLintegration, không diễn giải 0skipped là đã chạy SQL.

AuditTransactionTests dùng connection/transaction giả, suppressedSaveChanges trong bộ nhớ, không SQL engine/SQLite/file. ChangeTracker/ToQueryString chứng minh capture/translation, không atomicity SQL thực. Không tự chạy login/refresh hoặc Admin unauthorized request khi Audit bật trên database thật vì có thể phát sinh audit.

Host smoke dùng process-only Audit__Enabled=false, Notification__EnableHostedWorkers=false và Notification__EnableEmailNotifications=false; startup cảnh báo, cấu hình appsettings mặc định Audit=true không đổi. Hai GET401/Correlation và Swagger/Health đã kiểm tra; không authenticated/fullstack claim.

Preview-AuditUI.mjs chặn toàn bộ API/auth/Hub, Chromium có sẵn, không launcher E2E bị guard. 14luồng manual trong Phase13Report.md còn chờ dữ liệu được phép; không tạo audit giả/DBtest, không reset/retention/delete. Chi tiết Phase13Verification.txt. Hiện dừng13, chưa14.


## Giai đoạn 14 — Dashboard

Safe default670/670 backend (37Dashboard cases), frontend232/232/27files (17cases mới), build/lint đạt. Fake/metadata kiểm tra scope, role, date, formula, zero-fill và production query translation, không mở SQL.

Preview-DashboardUI.mjs intercept mọi API/auth/Hub, Chromium hiện có, ba role/mobile/desktop/filters/table, không fullstack. Smoke host5002 process-only Audit__Enabled=false và worker/emailfalse, ba GET401/Swagger/Health; no real login/refresh hoặc mainDBwrites.

SQL chỉ SELECT số bảng/migration/rows, không thêm Appointment giả. Aggregate populated dataset/load/authenticated HTTP còn chưa kiểm chứng. Xem Phase14Verification.txt và manual flows Phase14Report.md. Dừng14, không tự triển khai15.
