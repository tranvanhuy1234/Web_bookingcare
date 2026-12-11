> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo hoàn thành giai đoạn 1

## Kết quả

Đã khởi tạo trực tiếp tại D:\datlichkhambenh, workspace ban đầu trống. SDK 10.0.101, tất cả project target net10.0. Node 24.15.0. Không commit/push.

## Project Reference

| Project | Reference trực tiếp |
| --- | --- |
| Domain | Không có |
| Application | Domain |
| Infrastructure | Application, Domain |
| API | Application, Infrastructure |
| Tests | Domain, Application, API |

## Package trực tiếp

NuGet:
- Application: Microsoft.Extensions.DependencyInjection.Abstractions 10.0.15.
- Infrastructure: Microsoft.EntityFrameworkCore.SqlServer 10.0.15, Microsoft.EntityFrameworkCore.Design 10.0.15 (PrivateAssets=all).
- API: Swashbuckle.AspNetCore 11.0.1.
- Tests: Microsoft.NET.Test.Sdk 17.14.1, xunit 2.9.3, xunit.runner.visualstudio 3.1.4, coverlet.collector 6.0.4.
- Domain: không có package ngoài.

npm phiên bản thực tế trong package-lock.json:
- react 19.3.1, react-dom 19.3.1, react-router-dom 7.18.7.
- Dev: vite 8.4.2, @vitejs/plugin-react 6.3.1, oxlint 1.97.0, @types/react 19.3.3, @types/react-dom 19.3.0.
- Các package @types đi kèm template JavaScript của Vite, không có mã nguồn TypeScript.
- Playwright chỉ được cài tạm để kiểm tra và đã gỡ; không là dependency dự án.

## File chính và DI

- backend/BookingCare.sln: solution chứa năm project.
- backend/BookingCare.API/Program.cs: composition root, controllers, Swagger, CORS cho đúng http://localhost:5173 trong Development.
- backend/BookingCare.API/Controllers/HealthController.cs: GET /api/health.
- Application/DependencyInjection.cs và Infrastructure/DependencyInjection.cs: AddApplication(), AddInfrastructure(), chưa đăng ký nghiệp vụ. Scoped sẽ dùng cho DbContext, Repository, Unit of Work, business service.
- frontend/src/services/apiClient.js: Fetch, biến môi trường, status HTTP, JSON, lỗi kết nối.
- frontend/src/pages/public/HomePage.jsx: useState/useEffect và hủy request khi unmount.
- frontend/src/routes/AppRoutes.jsx, main.jsx: Routes và BrowserRouter.
- README.md, docs/Architecture.md, docs/DevelopmentGuide.md, docs/Roadmap.md, database/README.md: hướng dẫn tiếng Việt.
- .env.example được theo dõi; .env local được bỏ qua bởi .gitignore.

## Chạy ứng dụng

Tại gốc:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```

Terminal khác:
```powershell
cd frontend
npm.cmd run dev
```

Frontend: http://localhost:5173  
Swagger: http://localhost:5000/swagger  
Health: http://localhost:5000/api/health

## Kiểm tra thực tế

- dotnet restore: thành công.
- dotnet build --no-restore: thành công, 0 warning, 0 error.
- dotnet test --no-build --no-restore: exit 0, chưa có test case; không diễn giải là có test nghiệp vụ đã pass.
- npm install: thành công, audit báo 0 vulnerability.
- npm run build: thành công.
- npm run lint: thành công.
- Hai ứng dụng khởi động thành công tại cổng 5000 và 5173.
- Health: HTTP 200, đúng JSON Healthy / BookingCare API is running.
- Swagger HTML: HTTP 200; OpenAPI JSON có /api/health; UI render trong Chromium.
- CORS: origin localhost:5173 có Access-Control-Allow-Origin; origin ngoài không được cấp header.
- Chromium: frontend kết nối backend thật thành công; kiểm tra mô phỏng phản hồi chậm, lỗi mạng và HTTP 503 cho đúng trạng thái; không có lỗi JavaScript runtime.
- Solution build thành công, không có circular dependency.

Giới hạn mạng sandbox khi tải npm/NuGet đã được xử lý bằng quyền mạng được cấp. Dependency có cảnh báo bảo mật ban đầu đã được cập nhật; lần restore/build cuối không còn cảnh báo. Không có lỗi còn tồn tại đã biết trong phạm vi kiểm tra.

## Ngoài phạm vi

Chưa tạo entity nghiệp vụ, DbContext, database/table, migration, repository, Unit of Work, authentication/JWT/authorization, quản lý chuyên khoa/bác sĩ/bệnh nhân/lịch khám, đặt lịch và giao diện theo vai trò. Không thêm microservices, CQRS, MediatR, Redis, RabbitMQ, SignalR, Docker, thanh toán hoặc AI. Dừng ở giai đoạn 1.

## Cây mã nguồn thực tế

Bỏ qua bin, obj, node_modules, dist và file .env local. Thư mục rỗng có .gitkeep.

```text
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
    Entities/
      .gitkeep
    Enums/
      .gitkeep
    Exceptions/
      .gitkeep
    BookingCare.Domain.csproj
  BookingCare.Infrastructure/
    Data/
      Configurations/
        .gitkeep
      Seed/
        .gitkeep
    Migrations/
      .gitkeep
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
      .gitkeep
    UnitTests/
      Services/
        .gitkeep
      Validators/
        .gitkeep
    BookingCare.Tests.csproj
  BookingCare.sln
database/
  README.md
docs/
  Architecture.md
  DevelopmentGuide.md
  Phase1Report.md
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
