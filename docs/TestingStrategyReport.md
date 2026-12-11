# Báo cáo điều chỉnh chiến lược kiểm thử

Áp dụng cho toàn bộ dự án và giai đoạn 8–15. Không sửa nghiệp vụ, kiến trúc, connection string ứng dụng, entity/configuration, migration hoặc dữ liệu. Không xóa file, database hoặc cài thêm package/browser. Không triển khai giai đoạn 8.

## 1. Database hiện có và dung lượng

Kiểm kê chỉ đọc SQL Server localhost ghi nhận **36 database test, tổng 2019,25 MB file được cấp phát** (khoảng 1,97 GiB). BookingCareDB chính: data 8 MB, log 8 MB, được loại khỏi mọi đề xuất dọn test.

Tên và data/log của từng database: [TestingDatabaseInventory.txt](TestingDatabaseInventory.txt). Mục đích, tham chiếu và đánh giá từng tên: [TestingDatabaseReferences.md](TestingDatabaseReferences.md). Dung lượng là kích thước file đã cấp phát, không phải lượng dữ liệu thực dùng hoặc dung lượng chắc chắn thu hồi trên ổ C; một database test có file trên ổ D.

Database `BookingCareDB_Tests_6b58dccdd4e04ad6968a2f15a04b7930` còn được state E2E gần nhất tham chiếu. Các tên còn lại là ứng viên dọn sau xác nhận, không khẳng định đã ngừng sử dụng chỉ dựa trên prefix. Một số tên không tìm thấy trong docs/scripts đã quét; chưa xác định được lần chạy cụ thể. Không có database nào bị xóa.

## 2. Thành phần từng tạo database

- `SqlServerFixture.InitializeAsync`: trước đây nhận biến môi trường, yêu cầu GUID database chưa tồn tại rồi gọi MigrateAsync; tùy chọn thư mục file từng phát CREATE DATABASE. Hiện bỏ toàn bộ đường tạo/migrate/kết nối, CreateContext từ chối gọi trực tiếp.
- `scripts/Start-UserManagementE2E.ps1`: trước đây tạo tên GUID, đổi connection riêng, chạy EF database update, bootstrap Admin giả và start services. Hiện throw ngay đầu script, trước đổi env/tạo thư mục/start process; phần triển khai lịch sử giữ phía dưới để tham khảo.
- AuthTestFactory/WebApplicationFactory dùng context từ fixture và kiểm tra prefix, không tự tạo database độc lập. Các guard prefix được giữ, không đổi sang DB chính.
- Playwright config trước đây cho phép test ghi khi có prefix env; hiện chặn mọi lượt E2E trước chạy test/browser, kể cả có env cũ. Nguồn E2E giữ nguyên.
- Không tìm thấy appsettings.Testing.json, Testcontainers hoặc SQLite test factory trong dự án đã kiểm tra. Không thêm công nghệ thay thế.

## 3. Thay đổi file

Code/config: `backend/BookingCare.Tests/IntegrationTests/Data/SqlServerFixture.cs`, `backend/BookingCare.Tests/BookingCare.Tests.csproj`, `backend/BookingCare.Tests/Default.runsettings`, `scripts/Start-UserManagementE2E.ps1`, `frontend/playwright.config.js`.

Tài liệu mới: `AGENTS.md`, `docs/TestingGuide.md`, báo cáo này, `TestingDatabaseInventory.txt`, `TestingDatabaseReferences.md`. Cập nhật README, DevelopmentGuide, AuthDevelopmentGuide, Roadmap; thêm cảnh báo chính sách mới vào báo cáo Phase1–7/AuthenticationRefactor và tài liệu thiết kế frontend/quản lý liên quan. Các kết quả lịch sử không bị đổi thành kết quả mới. Artifact kiểm chứng mới nằm trong `backend/TestResults/TestingPolicy`.

## 4. Phân loại và lệnh chạy

Default.runsettings chỉ chọn UnitTests, DatabaseModelTests và DependencyInjection. Hai nhóm sau chỉ đọc EF metadata/resolve service trong bộ nhớ; không mở kết nối SQL. Mọi SqlServerFact/SqlServerTheory luôn Skip, không phụ thuộc biến môi trường cũ. SQL test source được giữ gồm Authentication, Users, Specialties, Profiles, Repositories, Persistence, Migration và SQL constraint tests.

Unit-only:

```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
```

Bộ mặc định không cần SQL:

```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release
```

Lệnh restore/build/frontend, hướng dẫn Swagger và giới hạn an toàn: [TestingGuide.md](TestingGuide.md).

## 5. Kết quả kiểm chứng sau điều chỉnh

| Kiểm tra | Kết quả |
|---|---|
| dotnet restore | Thành công, dependencies hiện có |
| Backend Release build | Thành công, 0 warning / 0 error |
| Unit-only | 46 passed / 0 failed |
| Mặc định Unit + metadata + DI | 66 passed / 0 failed |
| Bỏ filter mặc định bằng runsettings rỗng, có env test cũ không hợp lệ | 66 passed, 132 test entries skipped; không mở SQL |
| Pending model changes | Không có thay đổi so với migration cuối |
| 18 file schema/migration/snapshot/SQL đối chiếu baseline | 0 thay đổi |
| Frontend build | Thành công |
| Frontend lint | Thành công, không còn warning |
| Frontend Vitest | 49 passed / 0 failed, 8 file |
| E2E guard | Từ chối chạy đúng chính sách, không phải E2E passed |
| Swagger JSON hiện có | HTTP 200 |
| Public GET /api/doctors | HTTP 200 |
| GET /api/admin/doctors không token | HTTP 401 |
| Frontend /doctors | HTTP 200; Chromium có sẵn mở được trang, H1 “Đội ngũ bác sĩ” |

Lượt kiểm tra tất cả nguồn dùng settings rỗng chỉ để xác minh guard, không kích hoạt SQL tests. Theory bị Skip trước khi mở rộng data rows nên số entry 132 không tương đương 300 case SQL từng chạy trước đây. Không báo các entry này Passed.

API/UI chỉ đọc đã dùng dịch vụ đang chạy từ môi trường demo E2E cũ, không đổi connection string hay khởi tạo môi trường mới. Không tạo tài khoản, đăng nhập, sửa hồ sơ hoặc chạy fixture dữ liệu. Kiểm tra authorization có phiên, các luồng ghi và trạng thái UI chi tiết chưa thực hiện lại; component tests kiểm tra bằng API mock. Không cài browser mới.

## 6. Dung lượng thư mục và phương án dọn

Số đo tại lúc kiểm kê, MB theo 1024² byte, có thể tăng nhẹ khi build/test:

| Thư mục | MB | Loại / hướng xử lý |
|---|---:|---|
| backend/BookingCare.API/bin | 895,21 | Output có thể build lại; chỉ dọn sau khi dừng tiến trình dùng output |
| backend/BookingCare.Tests/bin | 879,62 | Output có thể build lại |
| backend/BookingCare.Infrastructure/bin | 6,02 | Output có thể build lại |
| backend/BookingCare.Application/bin | 0,84 | Output có thể build lại |
| backend/BookingCare.Domain/bin | 0,13 | Output có thể build lại |
| obj của 5 project | 7,09 | Tổng cache build; có thể restore/build lại |
| backend/TestResults | 33,96 | Có TRX/log/ảnh và MDF/LDF; KHÔNG xóa cả thư mục như cache |
| backend/BookingCare.API/TestResults | 0,05 | Artifact demo; cần xem nội dung trước dọn |
| frontend/node_modules | 119,32 | Dependency cần chạy/build; không tự xóa, khôi phục cần npm ci |
| frontend/dist | 0,34 | Output build lại được |

Không thấy file .bak trong workspace khi quét; không khẳng định máy không có backup ở nơi khác. Không thấy thư mục coverage cấp dự án trong phép đo. Log cũ nằm trong TestResults đã tính gộp, chưa đề xuất xóa riêng từng file. Không tạo hay kéo Docker image/container; chưa kiểm kê tài nguyên Docker toàn máy.

Ưu tiên: (1) Người dùng chọn chính xác database test không cần nữa từ bảng tham chiếu; kiểm tra phiên và dừng đúng tiến trình trước khi xử lý. (2) Có thể dọn output bin/obj/dist sau xác nhận, tiết kiệm khoảng 1,75 GiB trên ổ D, không giúp ổ C nếu chúng đang ở D. (3) Chọn riêng log/TRX/ảnh cũ cần bỏ; bảo toàn MDF/LDF đang được SQL Server quản lý. Không di chuyển/xóa trực tiếp file database và không dùng drop/reset trên BookingCareDB.

## 7. Giới hạn và bàn giao

Không chạy SQL integration và các E2E có ghi dữ liệu. Transaction, rollback, FK/unique/check constraint, RowVersion và concurrency trên SQL Server chưa được kiểm chứng lại sau thay đổi này; Mock/metadata tests không thay thế bằng chứng đó. Kết quả SQL/E2E các giai đoạn trước được lưu như lịch sử.

Sau điều chỉnh, restore/build và Unit Test không tự tạo database. Quy tắc được ghi ở AGENTS.md, TestingGuide và Roadmap để áp dụng các giai đoạn sau. Chờ người dùng quyết định chính xác database/file cần dọn; công việc này không thực hiện xóa dữ liệu hoặc chuyển sang giai đoạn 8.
