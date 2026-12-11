> Quy tắc kiểm thử hiện hành: [TestingGuide.md](TestingGuide.md) thay thế các hướng dẫn SQL/E2E cũ; không tạo database test hoặc chạy test ghi dữ liệu lên BookingCareDB.

# Chạy và kiểm thử Authentication local

## Chuẩn bị

Giữ .NET10 SDK, SQL Server, Node/Vite hiện có. Chạy từ gốc D:\datlichkhambenh:
```powershell
dotnet tool restore
dotnet restore backend/BookingCare.sln
dotnet build backend/BookingCare.sln
```
Không tạo migration mới ở giai đoạn4. Database cần tám migration giai đoạn2 đã được áp dụng; xem hướng dẫn cũ trước khi tạo database mới. Không drop/reset database.

## JWT secret

API đã có UserSecretsId; môi trường phát triển hiện tại đã lưu secret ngẫu nhiên ngoài source. Máy mới cần tự tạo secret, không dùng secret mẫu:
```powershell
$jwtBytes = New-Object byte[] 64
$jwtRng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$jwtRng.GetBytes($jwtBytes)
@{ 'Jwt:SecretKey' = [Convert]::ToBase64String($jwtBytes) } | ConvertTo-Json -Compress | dotnet user-secrets set --project backend/BookingCare.API
$jwtRng.Dispose()
Remove-Variable jwtBytes,jwtRng
```
Không in/list secrets vào log. Startup fail nếu thiếu key đủ mạnh. Production dùng secret manager/environment, issuer/audience và frontend HTTPS đúng deployment.

## SQL Server và SMTP

ConnectionStrings:DefaultConnection mẫu dùng localhost/BookingCareDB/Windows Authentication. Nếu instance khác, cấu hình đúng instance qua User Secrets/environment. SQL Authentication không ghi password vào source.

SMTP qua Email:Host/Port/Username/Password/SenderEmail/SenderName/EnableSsl/TimeoutSeconds. Lưu credentials trong User Secrets hoặc environment. SMTP chưa cấu hình không chặn startup/register/login. Sender kiểm tra cấu hình khi khôi phục mật khẩu; ngoài local Development vẫn yêu cầu TLS. Development plaintext chỉ localhost/127.0.0.1. Ví dụ cấu hình placeholder:
```powershell
$env:Email__Host = '<smtp-host>'
$env:Email__Port = '587'
$env:Email__EnableSsl = 'true'
$env:Email__Username = '<smtp-user>'
$env:Email__Password = '<smtp-secret>'
$env:Email__SenderEmail = '<sender-email>'
```
Không có SMTP Internet được cấu hình sẵn. Register không gửi Email; quên mật khẩu cần SMTP khả dụng.

DataProtection:KeyPath tùy chọn; mặc định user profile/BookingCare/Keys, Windows DPAPI. Giữ identity/key ring ổn định, ngoài Git. Production non-Windows cần bổ sung protected key provider trước khi triển khai.

## Frontend và chạy API

Frontend:BaseUrl và Frontend:AllowedOrigins cấu hình trusted link/CORS. Dev mặc định http://localhost:5173; production cần HTTPS.

```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```

Terminal khác:
```powershell
cd frontend
npm.cmd ci
# Chỉ copy nếu chưa có .env; không ghi đè cấu hình hiện có.
Copy-Item .env.example .env
npm.cmd run dev
```

.env.example dùng VITE_API_BASE_URL=/api và Vite proxy tới5000. Nếu .env cũ còn http://localhost:5000/api, cũng cần đúng CORS credentials và cùng site. Frontend5173, API5000, Health /api/health, Swagger /swagger.

## Bootstrap Admin chủ động

Chỉ chạy khi muốn tạo Admin mới trên đúng database đã kiểm tra. Không tự nâng quyền user đã tồn tại, không có password mặc định:
```powershell
$env:Bootstrap__Email = '<admin-email-moi>'
$env:Bootstrap__Password = '<mat-khau-manh-tu-15-den-128-ky-tu>'
dotnet run --project backend/BookingCare.API --launch-profile http -- --bootstrap-admin
Remove-Item Env:Bootstrap__Email
Remove-Item Env:Bootstrap__Password
```
Lấy password từ nguồn bí mật phù hợp khi chạy thật, không ghi secret thực vào shell history/tệp. Lệnh thoát sau bootstrap; không tạo Admin mỗi lần API khởi động. Không chạy bootstrap lên email tồn tại.

## Backend tests

Luôn database mới, prefix bắt buộc:
Các lệnh SQL/E2E tạo database riêng đã ngừng sử dụng. Xem TestingGuide.md; chỉ chạy unit/metadata/DI không mở SQL.
Fixture từ chối DB đã tồn tại/không đúng prefix, không drop; WebApplicationFactory thay DbContext và kiểm tra resolved DB. Fake email sender chỉ kiểm tra payload, không chứng minh SMTP thật.

## Frontend tests

```powershell
cd frontend
npm.cmd run build
npm.cmd run lint
npm.cmd test
```
Vitest/Testing Library có21 case hiện tại. React controlled forms, routing, Fetch/204/errors/cancellation và single-flight.

## E2E với SMTP collector local

Chỉ dùng database test đã migrate, không BookingCareDB. Ba terminal riêng:
```powershell
# Terminal SMTP, từ frontend:
node e2e/smtp-server.mjs
```
```powershell
# Terminal API, từ gốc; thay tên DB test đã được tạo/migrate:
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=BookingCareDB_Tests_<id>;Trusted_Connection=True;TrustServerCertificate=True;'
$env:Email__Host = '127.0.0.1'
$env:RateLimiting__PermitLimit = '10000'
$env:RateLimiting__AccountPermitLimit = '10000'
dotnet run --project backend/BookingCare.API --launch-profile http -- --require-test-database
```
```powershell
# Terminal Vite, từ frontend:
$env:VITE_API_BASE_URL = '/api'
npm.cmd run dev
```
Các lệnh SQL/E2E tạo database riêng đã ngừng sử dụng. Xem TestingGuide.md; chỉ chạy unit/metadata/DI không mở SQL.
Không bỏ guard. Collector chỉ listen127.0.0.1:1025/1026, giữ email giả trong memory; không deploy công khai, không relay Internet. Tắt các tiến trình/biến E2E sau dùng. Rate cao chỉ cho test; production vẫn limiter chuẩn và test429 riêng.

E2E kiểm tra SMTP local, verify/login/F5, forced invalid-access challenge để test refresh single-flight (không đợi15 phút thật), recovery/change, independent devices, tabs, revoke/logout-all, responsive mobile.

## Sự cố bàn giao

Đọc Phase4Incident.md trước khi dùng database chính. Ngày09/12/2026, sau khi người dùng cho phép, đã vô hiệu hóa9 tài khoản giả và thu hồi4 refresh token; giữ nguyên bản ghi. Xem Phase4RemediationVerification.txt. Không tự cleanup dữ liệu chính trong khi chạy tests.

Sau refactor: không còn verify-email/resend-verification/VerifiedUser hoặc EmailVerificationExpirationHours. Giữ Data Protection cho CSRF/cookie, SMTP cho Password Recovery. Response register giữ verificationEmailSent=false để tương thích, không auto-login. Xem AuthenticationRefactorReport.md.
