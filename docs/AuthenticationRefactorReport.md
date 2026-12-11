> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo refactor Authentication — bỏ xác minh Email bắt buộc

## A. Tổng quan

Đã chỉnh sửa trực tiếp workspace, không tạo lại dự án hoặc module mới.

Luồng mới: Register validate → chuẩn hóa Email → hash mật khẩu → tạo User + UserRole Patient + Patient profile → UnitOfWork SaveChanges nguyên tử → HTTP201 → Frontend chuyển Login với thông báo và Email điền sẵn → người dùng nhập mật khẩu để đăng nhập ngay → Access Token và Refresh Cookie → khu vực theo Role.

Register không gọi Email Service, không tạo verification token, không tự đăng nhập. User mới active/chưa xóa, IsEmailVerified=false, FailedLoginAttempts=0, LockoutEnd=null. Response thêm message “Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay.” Giữ isEmailVerified và verificationEmailSent=false để tương thích client cũ, không coi false là lỗi gửi thư.

IsEmailVerified không còn là điều kiện login/refresh/session/profile/Admin eligibility. Cột và giá trị tài khoản cũ được giữ nguyên. Không cập nhật hàng loạt.

## B. Backend

File sửa:
- Application/Services/Auth/AuthService.cs: bỏ dependency gửi verification và chặn login; bootstrap Admin mới cũng không gán verified giả.
- Application/Services/Auth/AuthUser.cs: eligibility chỉ active/chưa deleted/chưa lockout.
- Application/Services/Auth/AccountSecurityService.cs và Interfaces/Services/IAccountSecurityService.cs: chỉ giữ forgot/reset/change.
- Application/DTOs/Auth/Responses/RegisterResponse.cs: thông báo mới, giữ trường tương thích false.
- Application/Services/Users/UserManagementGuard.cs: bỏ verified khỏi account eligibility.
- Infrastructure/Repositories/UserRepository.cs: bỏ verification filter và verified trong CountEligibleAdmins; giữ lock/concurrency/projection.
- Application/Models/Queries/RepositoryQueries.cs: bỏ verification query filter.
- Application/Constants/PolicyNames.cs, API/Extensions/AuthorizationExtensions.cs: gỡ VerifiedUser, giữ AdminOnly/DoctorOnly/PatientOnly/DoctorOrAdmin và fallback authentication.
- API/Controllers/AuthController.cs: gỡ hai action, /auth/me chỉ yêu cầu Authorize hiện có; thông báo forgot trung tính, không khẳng định đã gửi.
- API/Security/AuthenticationSessionValidator.cs: không tự thêm claim email_verified=true; vẫn kiểm tra JWT/family/current roles qua TokenService.
- API/Controllers/UsersController.cs: bỏ query isEmailVerified, giữ16 action User Management.
- API/Extensions/RateLimitingExtensions.cs: dọn type resend khỏi account limiter.
- Application/DependencyInjection.cs, Infrastructure/SecurityDependencyInjection.cs, Application/Common/AuthSettings.cs và API/appsettings.json: dọn DI/config verification; SMTP không ValidateOnStart.
- Infrastructure/Email/SmtpEmailSender.cs: kiểm tra SMTP tại thời điểm recovery, thiếu cấu hình/lỗi trả false và log an toàn, giữ TLS ngoài loopback Development.
- Tests/AuthTestFactory, AuthenticationTests, UserManagementTests, SecurityPrimitiveTests: default test user chưa verified, thêm kiểm chứng mới và bỏ test tính năng đã gỡ.

File xóa sau kiểm tra reference:
1. Application/DTOs/Auth/Requests/VerifyEmailRequest.cs.
2. Application/DTOs/Auth/Requests/ResendVerificationRequest.cs.
3. Application/Validators/Auth/VerifyEmailRequestValidator.cs.
4. Application/Validators/Auth/ResendVerificationRequestValidator.cs.
5. Application/Interfaces/Security/IEmailVerificationTokenProvider.cs.
6. Infrastructure/Security/EmailVerificationTokenProvider.cs.
7. frontend/src/pages/public/VerifyEmailPage.jsx.

Giữ IEmailSender/SmtpEmailSender, reset token/repository/validators, SMTP config. Giữ Data Protection và key ring/DPAPI cho CSRF/cookie. Không đổi package, token lifetime hoặc password policy.

11 API nghiệp vụ còn lại:
| Method | Endpoint |
|---|---|
| POST | /api/auth/register |
| POST | /api/auth/login |
| POST | /api/auth/refresh |
| POST | /api/auth/logout |
| POST | /api/auth/logout-all |
| POST | /api/auth/forgot-password |
| POST | /api/auth/reset-password |
| POST | /api/auth/change-password |
| GET | /api/auth/me |
| GET | /api/auth/sessions |
| DELETE | /api/auth/sessions/{sessionId} |

GET /api/auth/csrf là endpoint kỹ thuật thứ12, không tính vào11 nghiệp vụ. Swagger không còn verify-email/resend-verification. Unknown route chưa authenticated có thể bị fallback401; dùng valid JWT kiểm tra hai route đã gỡ trả404.

## C. Frontend

File sửa:
- RegisterPage.jsx: chuyển Login sau success, notice và Email trong Router State; không password/token trong Router State.
- LoginPage.jsx, LoginForm.jsx và AuthForm.jsx: Email điền sẵn qua initialValues; password vẫn trống, giữ controlled form/loading/errors/visibility.
- authService.js và AppRoutes.jsx: gỡ verify/resend method, import và /verify-email route.
- ProfilePage.jsx, UserDetailPage.jsx: giữ Email, bỏ thông báo verification.
- UserStatusBadge.jsx: Deleted → Inactive → Locked → Active.
- UserFilters.jsx: bỏ filter xác minh; các bộ lọc khác giữ nguyên.
- ManageUsersPage.jsx: bỏ lời nhắc xác minh trong confirm.
- userManagement.test.jsx, RegistrationFlow.test.jsx mới, e2e/auth.spec.js và e2e/users.spec.js: cập nhật hành vi.

AuthContext, ProtectedRoute, RoleRoute, apiClient, single-flight và cross-tab logic giữ nguyên vì không dùng verification để quyết định isAuthenticated. Không thêm dependency frontend hoặc Circular Import.

## D. Database

19 bảng nghiệp vụ,8 migration; Users.IsEmailVerified vẫn tồn tại. Không sửa Entity/Configuration/Enum/index/constraint/PK/FK, không migration mới.

18 protected files trong Phase4Baseline (8 migration +8 designer +snapshot +BookingCareDB.sql) có0 thay đổi SHA256. EF: “No changes have been made to the model since the last migration.”

Database chính chỉ được đọc để kiểm chứng:9 user,9 inactive từ xử lý sự cố giai đoạn4. Không sửa giá trị IsEmailVerified hoặc dữ liệu cũ trong đợt refactor. SQL test fixtures chỉ ghi database mới có prefix BookingCareDB_Tests_, không xóa/drop/reset database chính. sysdiagrams và __EFMigrationsHistory không tính vào19 bảng nghiệp vụ.

## E. Kiểm thử

| Kiểm tra | Kết quả |
|---|---|
| dotnet restore | Thành công |
| dotnet build | Thành công,0 warning/error |
| Backend tests | 271 Passed,0 Failed,0 Skipped |
| Frontend build | Thành công |
| Frontend lint | Sạch |
| Vitest | 35 Passed,0 Failed,0 Skipped;6 files |
| Playwright fullstack | 8 Passed,0 Failed,0 Skipped;26.6s |
| Health | HTTP200 |
| Swagger | 11 auth business +1 csrf, không còn2 route cũ;16 User/Role action giữ nguyên |
| Pending model changes | Không có |
| Protected schema hashes | 0 thay đổi |

SQL test DB: BookingCareDB_Tests_596c16443aa54333a1009c2a1aee015f.
TRX: backend/TestResults/AuthRefactor/auth-refactor.trx.
E2E DB: BookingCareDB_Tests_b698b69d77144818b07416f5c84864e3.

Backend kiểm chứng registration atomic/Patient-only/no SMTP, IsEmailVerified=false, verified và unverified đều login/profile/refresh được; startup không có SMTP vẫn register/login, forgot response trung tính; removed routes/Swagger; hồi quy password/lockout/inactive/deleted/replay/revoke/roles/ownership/concurrency/User Management/avatar. Default AuthTestFactory hiện tạo user chưa verified nên các hồi quy chạy trên đúng trạng thái này. Test legacy verified=true chỉ sửa dữ liệu giả trong test DB riêng để mô phỏng tài khoản cũ.

E2E kiểm chứng Register→Login ngay với Email điền sẵn/password trống, F5, refresh single-flight, logout/logout-all, session revoke và tabs/devices, Password Recovery qua SMTP collector thật, reset/change và User Management16 API/role revocation/soft-delete/restore/avatar/mobile. Không mock API cho E2E.

Các lỗi test phát sinh đã sửa: tham chiếu biến verification cũ trong test Admin, regex trong test E2E và locator status trùng với phần tử output của test Router State. Không để lại test fail/skip.

Chưa kiểm thử SMTP Internet hoặc deploy production, load/penetration testing, browser matrix ngoài Chromium hoặc native assets Linux. SMTP collector local không chứng minh thư vào inbox Internet.

## F. Bảo mật và quyết định kỹ thuật

Giữ PasswordHasher/PBKDF2/salt, minimum15–128 và Unicode/space policy, unique normalized Email, JWT signature/issuer/audience/lifetime/algorithm, HttpOnly refresh cookie, rotation/replay/family lifetime, session revocation, account lockout/rate limit, CSRF/CORS, role/policy/resource ownership, transaction/UoW/repositories/DI.

Admin eligibility bỏ verified nhưng giữ role/active/chưa deleted/lockout và global SQL lock → actor/target User locks tăng dần, recheck actor sau chờ. Không cho phép mất Admin cuối hoặc tự disable/delete/remove Admin; test hồi quy giữ nguyên cơ chế.

SMTP không còn là startup dependency bắt buộc vì chỉ phục vụ recovery. Validation được chuyển vào sender, không nới plaintext ngoài local Development. Lỗi gửi có log loại lỗi an toàn, response public trung tính cho cả known/unknown email, không trả delivery success sai hoặc lộ tài khoản. Token reset chỉ hash, gửi đúng Email đăng ký, một lần, expiry/ownership/revocation giữ nguyên.

IsEmailVerified response được giữ để tương thích, không làm quyền; query filter bỏ. VerificationEmailSent được giữ false để không phá JSON shape cũ; Frontend chỉ dùng message mới. Data Protection giữ nguyên dù provider verification đã xóa.

Email hiện chưa được chứng minh quyền sở hữu và không phải bằng chứng xác thực danh tính thật. Có thể đăng ký sai hoặc mạo danh địa chỉ Email; Password Recovery vẫn yêu cầu chứng minh sở hữu token được gửi đến hộp thư, không cho đổi mật khẩu tùy ý. Có thể bổ sung xác minh lại bằng quyết định nghiệp vụ tương lai, không giả lập verified=true cho user mới/cũ.

Không triển khai module mới, không sang giai đoạn6, không commit/push; workspace hiện không có Git metadata. Các báo cáo Phase4/Phase5 giữ làm bằng chứng lịch sử, tài liệu vận hành/thiết kế đã cập nhật nghiệp vụ mới.

