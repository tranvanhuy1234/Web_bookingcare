> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo giai đoạn4 — Authentication & Authorization

## A. Tổng quan

Đã triển khai Authentication & Authorization cho ASP.NET Core và React trong workspace hiện tại. Có đăng ký Patient, login/logout/logout-all, JWT, refresh rotation/replay, sessions/revoke, forgot/reset/change password, verify/resend email, lockout, role/policy/ownership sessions, CSRF, limiter và exception handling.

Giữ .NET10/EF10.0.15/React JavaScript, 19 bảng nghiệp vụ và8 migration. Không thêm CRUD user/doctor/specialty/schedule/appointment hoặc sang giai đoạn5.

**Sự cố đã xử lý theo phê duyệt ngày09/12/2026:** lần test host đầu capture connection string sai và tạo9 account giả trong BookingCareDB. Đã sửa test harness/guard; sau khi người dùng cho phép, đã vô hiệu hóa9 account và thu hồi4 refresh token, giữ nguyên mọi bản ghi. Xem Phase4Incident.md và Phase4RemediationVerification.txt. Không mô tả sự cố là chưa từng ảnh hưởng database chính hoặc coi kiểm thử local là chứng nhận production.

Các lỗi đã sửa: test factory connection override, rate-limit config test capture, SMTP collector socket-reset, password label accessibility, reset password clear client session, Swagger bị fallback policy chặn. Build từng gặp file-lock khi API E2E đang chạy; đã dừng đúng process trước build lại sạch.

## B. Mã nguồn và dependency

Application mới:
- DTOs/Auth/Requests:7 request record; Responses:AuthResponse/CurrentUserDto/RegisterResponse/SessionDto/MessageResponse và TokenResult nội bộ.
- Services/Auth:AuthService,TokenService,AccountSecurityService,AuthUser helper.
- Interfaces/Services:3 service; Security:password/JWT/secure token/email verification/current user; Email:IEmailSender; Persistence:IAuthSecurityStore.
- Validators/Auth:7 validator và AuthValidation.
- Common/AuthSettings, Constants/RoleNames/PolicyNames, các exception auth/persistence conflict.
- DependencyInjection đăng ký service/validator.

Infrastructure mới:
- Security:PasswordHasher,JwtTokenGenerator,SecureTokenGenerator,EmailVerificationTokenProvider.
- Options:JwtOptions,AuthenticationOptions,EmailOptions.
- Email/SmtpEmailSender; Persistence/AuthSecurityStore; SecurityDependencyInjection.
- Giữ Repository/UoW/AppDbContext/model giai đoạn3.

API mới/sửa:
- AuthController có13 business action và CSRF kỹ thuật.
- CurrentUserService,AuthenticationSessionValidator,RefreshTokenCookieManager.
- Authentication/Authorization/Cors/RateLimiting/Swagger extensions; ExceptionMiddleware/AuthCsrfMiddleware.
- Program, HealthController AllowAnonymous, appsettings/Development, csproj/UserSecretsId.
- Swagger middleware Development trước fallback auth; API không tự migrate.

Frontend mới/sửa:
- AuthContext/authContextValue, useAuth/useEmailLink, authRuntime/authService/apiClient.
- Reusable form/button/input/password/session card/header/footer, Main/Auth layouts.
- Login/Register/Forgot/Reset/Verify/Change/Sessions, dashboard placeholder Admin/Doctor/Patient,403/404.
- Protected/Public/RoleRoute, AppRoutes, main, Vietnamese CSS/home, referrer policy.
- Vite proxy, .env.example, tests/Vitest setup, Playwright config/E2E/SMTP collector.

Packages bổ sung:
- API Microsoft.AspNetCore.Authentication.JwtBearer10.0.15.
- Infrastructure System.IdentityModel.Tokens.Jwt8.19.2 và FrameworkReference Microsoft.AspNetCore.App.
- Application Microsoft.Extensions.Logging.Abstractions10.0.15.
- Tests Microsoft.AspNetCore.Mvc.Testing10.0.15.
- Bỏ Configuration.Abstractions trực tiếp ở Infrastructure vì shared framework đã cung cấp, tránh NU1510.
- Dev npm:Vitest5.1.2, Testing Library React16.3.3/jest-dom8.0.0/user-event14.6.14, jsdom31.0.1, Playwright1.65.2. Không đổi React/Vite major hoặc thêm Axios/Redux/TypeScript.

Không có git repository trong workspace nên không có git diff/status hợp lệ; không khởi tạo/reset/commit/push. Cây thư mục thực tế ở cuối báo cáo.

## C. Authentication

Controller → Application service → repository/security abstraction → UoW/AppDbContext → SQL Server.

Registration chỉ Patient, normalized email + unique constraint, user/role/profile cùng SaveChanges. Test SQL đã chứng minh rollback User insert khi Patient write thất bại. Email gửi sau commit, false không rollback account; RegisterResponse thêm verificationEmailSent.

PasswordHasher của ASP.NET Core,210000 iterations, rehash khi cần. Password15–128, Unicode/space giữ nguyên, denylist local hữu hạn. Unknown login chạy dummy hash. Login dưới user lock, sai5 lần khóa15 phút, thành công reset counter; unverified403 chỉ sau correct password.

JWT HS25615 phút, key ngẫu nhiên tối thiểu64 byte ngoài source, claims chuẩn, validate signature/issuer/audience/lifetime/algorithm/required claims. Access chỉ memory. Refresh32 byte CSPRNG, DB chỉ SHA256hash; expiry7 ngày, family tuyệt đối30 ngày từ root. Rotation link và revoke nguyên tử; strict replay revoke family, log event không token.

Verify dùng Data Protection24 giờ, bound user/email/purpose. Reset random token15 phút/single-use; reset/change revoke các phiên và reset token liên quan, không auto-login hoặc mở lại disabled/deleted. SMTP phục vụ auth, không notification module.

## D. Authorization

Fallback authenticated, Health/public auth AllowAnonymous. Policies AdminOnly/DoctorOnly/PatientOnly/DoctorOrAdmin/VerifiedUser. DB role nguồn chính thức; validator xây principal bằng role hiện tại trên mỗi request. JWT còn hạn không giữ được role đã thu hồi.

ICurrentUserService API đọc principal đã xác thực, Application không HttpContext. Session revoke lọc cả current UserId và family, không sở hữu404; Admin không bypass. Chưa ownership handler cho tài nguyên nghiệp vụ chưa triển khai. Test policy controller chỉ ở test assembly, không production endpoint.

## E. API

13 business endpoint được mô tả đầy đủ request/response/status/auth/cookie/CSRF trong AuthAPI.md:
register,login,refresh,logout,logout-all,forgot-password,reset-password,change-password,verify-email,resend-verification,me,sessions,DELETE sessions/{id}.

GET csrf là endpoint kỹ thuật bổ sung, không business thứ14. Mọi mutation cần Origin+antiforgery pair/header. Bearer/CSRF trong Swagger được cấu hình; không trả User/hash/raw refresh JSON. TokenResult chỉ nội bộ và controller trả Response riêng.204 không body. Errors ProblemDetails an toàn, không raw SQL/stack/token.

Toàn bộ13 endpoint có integration test; browser kiểm tra các flow chính, API/unit cover resend và các failure case. Không public test endpoint hoặc Admin registration.

## F. Frontend

AuthContext/useAuth giữ session memory, loading khi restore, roles derived. authService tách network; Fetch client parse204/ProblemDetails, AbortSignal, errors0/400/401/403/429. Chỉ retry401 challenge từ authentication middleware một lần, không retry network mutation không xác định.

Single-flight trong tab, Web Locks/BroadcastChannel giữa tab khi có; fallback thiếu API có thể strict-replay/logout. Revision/blocked ngăn refresh cũ khôi phục sau logout. Error mạng không tự xóa session hiện có. F5 refresh cookie, route chờ restore trước redirect.

Forms controlled, validation/loading/error/password visibility, không role selector. Email token remove URL, không auto-verify GET/effect. Route role ưu tiên Admin/Doctor/Patient, dashboard chỉ placeholder. Logout-all có confirm, sessions hỗ trợ revoke current/other. UI không thay backend authorization.

## G. SOLID và pattern

SRP:AuthService login/register,TokenService sessions,AccountSecurityService password/email; controller HTTP, hasher/JWT/SMTP riêng.
OCP:IEmailSender/IJwtTokenGenerator cho phép đổi provider không sửa workflow.
LSP:implementation đáp ứng hợp đồng, không fake method NotSupported production.
ISP:security interfaces theo trách nhiệm, không Security service khổng lồ.
DIP:Application chỉ Domain/abstraction/BCL/DI/logging abstractions, không EF/Infrastructure.
Repository/UoW giai đoạn3 được tái sử dụng; AuthSecurityStore bổ sung SQL atomic operations hẹp, không tự Save.
DI constructor/scoped cho context/repository/UoW/service/current-user/validator, stateless generator singleton; không singleton dùng scoped repo.
Options validate JWT/Auth/Email/Frontend/limiter; không yếu-key fallback.

## H. Transaction và concurrency

sp_getapplock Exclusive transaction-owned theo User, timeout10 giây, cùng SQL connection/UoW. Login/refresh/revoke/logout-all/reset/change cùng cơ chế. Không SMTP trong transaction.

Đã kiểm chứng SQL Server: đồng thời register unique, failed-login counter không lost update, hai refresh không cùng thắng và replay revoke family, hai reset chỉ một dùng token, refresh đối đầu logout-all/reset, rollback User khi Patient thất bại. Root/history tokens được giữ để absolute expiry/replay.

Không tự retry commit/lỗi mạng chưa rõ kết quả; scope rollback không tái dùng theo UoW cũ. Login mới bằng credentials hợp lệ sau logout-all có thể tạo session mới; khóa tuyến tính hóa không có nghĩa chặn mọi login tương lai. Chưa load/distributed/mất kết nối production hoặc toàn bộ business race khác.

## I. Kiểm thử

Kết quả cuối:
- Backend restore thành công; build0 warning/0 error.
- Backend **220 Passed,0 Failed,0 Skipped**, gồm181 SQL Server và39 unit/DI/model không cần SQL.
- Frontend npm ci/build/lint thành công, npm audit0 vulnerability.
- Vitest **21 Passed,0 Failed**.
- Chromium **6 E2E Passed,0 Failed**.
- Không pending model changes; migration/snapshot/schema script giữ nguyên.
- Health/Swagger được kiểm tra HTTP và regression test.

Backend final DB:BookingCareDB_Tests_d21aef7b9bf44039b0ab84fb6f711f34. E2E DB:BookingCareDB_Tests_eb786ad93b784652abbd91be7e42ad80. Test DB giữ lại, không drop/reset. Guard không chỉ kiểm tra config mà kiểm tra DbContext resolve thực tế.

E2E:register→SMTP local→verify→login, F5, denied Admin route, sessions/logout; parallel forced-invalid access challenge chỉ1 refresh/tab; forgot/reset/change; independent devices revoke; multi-tab restore; mobile390px; logout-all confirm và revoke devices. Forced invalid-access test không phải chờ15 phút thật, JWT expiry riêng đã được test backend.

SMTP E2E là giao thức thực tới collector loopback, không Internet delivery. Fake sender integration không được báo là SMTP thực. Chưa real SMTP credentials/inbox, penetration/load test hoặc production medical compliance. Không báo các phần này pass.

Bằng chứng backend/TestResults/Phase4.trx, Playwright/.last-run.json, docs/Phase4Verification.txt. Test artifacts bị Git ignore. Sự cố first-run8 assertion failures được ghi lại, không che bằng kết quả cuối.

## J. Hướng dẫn chạy

AuthDevelopmentGuide.md chứa đầy đủ SQL/secret/SMTP/frontend/Admin/tests. Máy hiện tại có JWT secret random trong User Secrets, không đưa vào báo cáo. Máy mới tự sinh64 byte; production dùng secret manager. SMTP Internet chưa cấu hình.

Từ gốc:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```
Frontend:
```powershell
cd frontend
npm.cmd ci
npm.cmd run dev
```

Mặc định .env.example=/api,Vite proxy5000; giữ .env cũ nếu có chủ ý và đúng CORS. Swagger5000/swagger, Health5000/api/health. Mutation Swagger phải lấy CSRF đúng identity trước và nhập X-CSRF-TOKEN.

Bootstrap Admin chỉ cờ --bootstrap-admin, email/password từsecret, không auto-upgrade account tồn tại; xóa bootstrap config sau dùng. Chưa bootstrap Admin trên database chính trong phiên này.

Đã thực thi script vô hiệu9 fake accounts/thu hồi token sau khi người dùng cho phép ngày09/12/2026. Xem Phase4Incident.md và Phase4RemediationVerification.txt; không xóa dữ liệu.

## K. Quyết định kỹ thuật và bàn giao

- Dùng PasswordHasher không dùng full Identity schema; System.Net.Mail cho SMTP tối thiểu, không thêm mail framework trùng lặp.
- AuthSettings ở Application và options binding ở Infrastructure, không kéo EF/ASP.NET vào Application.
- SQL app lock thay schema/concurrency column; strict replay không grace window, chấp nhận tradeoff cần login lại khi client retry trùng.
- Header CSRF kỹ thuật+Origin cho tất cả auth mutation; host-only Strict cookie, same-site/proxy, không cross-site mặc định.
- Memory-only auth runtime và browser coordination có fallback được ghi rõ.
- Data Protection user-profile/DPAPI Windows; production non-Windows fail closed tới khi có encrypted provider.
- Limiter in-memory, forwarded headers không tự trust; cần deployment-specific proxy/distributed design ở tương lai.
-401 login chung,403 verified sau password,409 duplicate enumeration tradeoff,404 session ownership,500 DB lỗi không biến thành400.
- Logging replay chỉ event chung; không body/token/hash/secret.
- Thêm --require-test-database và guard test host sau sự cố; không sửa DB chính để che dấu ảnh hưởng.
- Script remediation chỉ disable/revoke, không DELETE/DROP, đã thực thi sau phê duyệt ngày09/12/2026;9 User bị vô hiệu hóa,4 refresh token thu hồi,0 reset token cần thu hồi.
- Dừng giai đoạn4; sự cố dữ liệu đã xử lý theo phê duyệt, vẫn cần đánh giá deployment trước production, không tự sang User Management.

## Cây thư mục thực tế

Loại bin,obj,TestResults,node_modules,dist,.env local và Git metadata.
```text
.config/
  dotnet-tools.json
backend/
  BookingCare.API/
    Controllers/
      AuthController.cs
      HealthController.cs
    Extensions/
      .gitkeep
      AuthenticationExtensions.cs
      AuthorizationExtensions.cs
      CorsExtensions.cs
      RateLimitingExtensions.cs
      SwaggerExtensions.cs
    Middlewares/
      .gitkeep
      AuthCsrfMiddleware.cs
      ExceptionMiddleware.cs
    Properties/
      launchSettings.json
    Security/
      AuthenticationSessionValidator.cs
      CurrentUserService.cs
      RefreshTokenCookieManager.cs
    appsettings.Development.json
    appsettings.json
    BookingCare.API.csproj
    BookingCare.API.http
    Program.cs
  BookingCare.Application/
    Common/
      Pagination/
        CursorPagedResult.cs
        PagedResult.cs
        PaginationParams.cs
      .gitkeep
      AuthSettings.cs
    Constants/
      PolicyNames.cs
      RoleNames.cs
    DTOs/
      Appointments/
        .gitkeep
      Auth/
        Requests/
          ChangePasswordRequest.cs
          ForgotPasswordRequest.cs
          LoginRequest.cs
          RegisterRequest.cs
          ResendVerificationRequest.cs
          ResetPasswordRequest.cs
          VerifyEmailRequest.cs
        Responses/
          AuthResponse.cs
          CurrentUserDto.cs
          MessageResponse.cs
          RegisterResponse.cs
          SessionDto.cs
          TokenResult.cs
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
      ConflictException.cs
      ForbiddenException.cs
      NotFoundException.cs
      PersistenceConflictException.cs
      UnauthorizedException.cs
      ValidationException.cs
    Interfaces/
      Email/
        IEmailSender.cs
      Persistence/
        IAuthSecurityStore.cs
        IUnitOfWork.cs
      Repositories/
        Common/
          IAddRepository.cs
          IReadRepository.cs
          IRepository.cs
          IUpdateRepository.cs
          IWriteRepository.cs
        .gitkeep
        IAppointmentRepository.cs
        IAppointmentStatusHistoryRepository.cs
        IAuditLogRepository.cs
        IConversationRepository.cs
        IDoctorRepository.cs
        IDoctorScheduleRepository.cs
        IMessageRepository.cs
        INotificationRepository.cs
        IPasswordResetTokenRepository.cs
        IPatientRepository.cs
        IRefreshTokenRepository.cs
        IReviewRepository.cs
        IRoleRepository.cs
        ISpecialtyRepository.cs
        IStatisticsRepository.cs
        ITimeSlotRepository.cs
        IUserRepository.cs
      Security/
        .gitkeep
        ICurrentUserService.cs
        IEmailVerificationTokenProvider.cs
        IJwtTokenGenerator.cs
        IPasswordHasher.cs
        ISecureTokenGenerator.cs
      Services/
        .gitkeep
        IAccountSecurityService.cs
        IAuthService.cs
        ITokenService.cs
    Mappings/
      .gitkeep
    Models/
      Queries/
        RepositoryQueries.cs
        RepositoryReadModels.cs
      Statistics/
        AppointmentStatistics.cs
    Services/
      Auth/
        AccountSecurityService.cs
        AuthService.cs
        AuthUser.cs
        TokenService.cs
      .gitkeep
    Validators/
      Auth/
        AuthValidation.cs
        ChangePasswordRequestValidator.cs
        ForgotPasswordRequestValidator.cs
        LoginRequestValidator.cs
        RegisterRequestValidator.cs
        ResendVerificationRequestValidator.cs
        ResetPasswordRequestValidator.cs
        VerifyEmailRequestValidator.cs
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
    Email/
      SmtpEmailSender.cs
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
    Options/
      AuthenticationOptions.cs
      EmailOptions.cs
      JwtOptions.cs
    Persistence/
      .gitkeep
      AuthSecurityStore.cs
      UnitOfWork.cs
    Repositories/
      Common/
        AppendRepository.cs
        AppointmentStates.cs
        EntityRepository.cs
        QueryPaging.cs
        ReadRepository.cs
        Repository.cs
      .gitkeep
      AppointmentRepository.cs
      AppointmentStatusHistoryRepository.cs
      AuditLogRepository.cs
      ConversationRepository.cs
      DoctorRepository.cs
      DoctorScheduleRepository.cs
      MessageRepository.cs
      NotificationRepository.cs
      PasswordResetTokenRepository.cs
      PatientRepository.cs
      RefreshTokenRepository.cs
      ReviewRepository.cs
      RoleRepository.cs
      SpecialtyRepository.cs
      StatisticsRepository.cs
      TimeSlotRepository.cs
      UserRepository.cs
    Security/
      .gitkeep
      EmailVerificationTokenProvider.cs
      JwtTokenGenerator.cs
      PasswordHasher.cs
      SecureTokenGenerator.cs
    BookingCare.Infrastructure.csproj
    DependencyInjection.cs
    SecurityDependencyInjection.cs
  BookingCare.Tests/
    IntegrationTests/
      Authentication/
        AdditionalAccountSecurityTests.cs
        AuthenticationTests.cs
        AuthTestFactory.cs
        JwtAuthorizationAndTransportTests.cs
        RegistrationAtomicityTests.cs
        TokenAndAccountSecurityTests.cs
      Data/
        DatabaseModelTests.cs
        MigrationTests.cs
        SqlServerConstraintTests.cs
        SqlServerFixture.cs
        TestScenario.cs
      DependencyInjection/
        RepositoryDependencyInjectionTests.cs
      Persistence/
        UnitOfWorkCleanupTests.cs
        UnitOfWorkTests.cs
      Repositories/
        ChatAuditRepositoryTests.cs
        GenericRepositoryTests.cs
        NotificationReviewStatisticsTests.cs
        ProfileRepositoryTests.cs
        RepositoryTestBase.cs
        ScheduleAppointmentRepositoryTests.cs
      .gitkeep
    UnitTests/
      Pagination/
        PaginationTests.cs
      Security/
        SecurityPrimitiveTests.cs
      Services/
        .gitkeep
      Validators/
        .gitkeep
    BookingCare.Tests.csproj
  BookingCare.sln
database/
  BookingCareDB.sql
  Phase4IncidentRemediationReview.sql
  README.md
docs/
  Architecture.md
  AuthAPI.md
  AuthDevelopmentGuide.md
  AuthenticationDesign.md
  AuthorizationDesign.md
  BusinessRules.md
  DatabaseDesign.md
  DevelopmentGuide.md
  ERD.md
  FrontendAuthDesign.md
  Phase1Report.md
  Phase2Report.md
  Phase2Verification.txt
  Phase3Report.md
  Phase3Verification.txt
  Phase4Incident.md
  Phase4Report.md
  Phase4Verification.txt
  RepositoryDesign.md
  Roadmap.md
  Security.md
  UnitOfWorkDesign.md
frontend/
  e2e/
    auth.spec.js
    smtp-server.mjs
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
      auth/
        AuthForm.jsx
        AuthForms.test.jsx
        LoginForm.jsx
        PasswordInput.jsx
        RegisterForm.jsx
        SessionCard.jsx
      common/
        .gitkeep
        Button.jsx
        ErrorMessage.jsx
        Input.jsx
        Loading.jsx
      doctor/
        .gitkeep
      layout/
        .gitkeep
        Footer.jsx
        Header.jsx
    constants/
      .gitkeep
      roles.js
    context/
      .gitkeep
      AuthContext.jsx
      authContextValue.js
    hooks/
      .gitkeep
      useAuth.js
      useEmailLink.js
    layouts/
      .gitkeep
      AuthLayout.jsx
      MainLayout.jsx
    pages/
      account/
        ChangePasswordPage.jsx
        RoleDashboard.jsx
        SessionsPage.jsx
      admin/
        .gitkeep
        AdminDashboard.jsx
      doctor/
        .gitkeep
        DoctorDashboard.jsx
      errors/
        ForbiddenPage.jsx
        NotFoundPage.jsx
      patient/
        .gitkeep
        PatientDashboard.jsx
      public/
        ForgotPasswordPage.jsx
        HomePage.jsx
        LoginPage.jsx
        RegisterPage.jsx
        ResetPasswordPage.jsx
        VerifyEmailPage.jsx
    routes/
      AppRoutes.jsx
      AuthRoutes.test.jsx
      ProtectedRoute.jsx
      PublicRoute.jsx
      RoleRoute.jsx
    services/
      apiClient.js
      apiClient.test.js
      authRuntime.js
      authService.js
      authService.test.js
    test/
      setup.js
    utils/
      .gitkeep
      validation.js
    App.jsx
    index.css
    main.jsx
  .env.example
  .gitignore
  .oxlintrc.json
  index.html
  package.json
  package-lock.json
  playwright.config.js
  README.md
  vite.config.js
README.m/
.gitignore
README.md
```
