> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo giai đoạn 5 — User Management

## A. Tổng quan

Đã triển khai USER01–USER29 trên Backend và React, đủ 16 API mới. Có hồ sơ, tên/điện thoại/avatar, danh sách/chi tiết, tìm kiếm/filter/sort/pagination, trạng thái, soft-delete/restore, Role management, Admin protection và session revocation.

Không đổi 19 bảng nghiệp vụ, Entity/Configuration/Enum, migration/snapshot hoặc script schema. Không tạo API tài khoản mới, đổi Email, khám bệnh, thống kê hoặc chuyển giai đoạn 6. Giữ .NET10, EF10.0.15, React JavaScript/Vite và Authentication/Repository/UoW hiện có.

Phạm vi chức năng hoàn tất local. Các giới hạn production và kiểm thử chưa thực hiện được ghi tại I/J/M. Giai đoạn này không ghi dữ liệu kiểm thử vào BookingCareDB chính;9 user giả từ sự cố giai đoạn4 vẫn được giữ inactive theo phê duyệt trước đó.

## B. Mã nguồn thực tế

Các thư mục đã có ngoài phần dưới được giữ nguyên.

```text
backend/
  BookingCare.Domain/                         giữ nguyên 19 entity/7 enum
  BookingCare.Application/
    DTOs/Users/UserDtos.cs                     6 DTO/request records
    DTOs/Roles/RoleDtos.cs                     3 records
    Interfaces/Services/IUserService.cs
    Interfaces/Services/IRoleService.cs
    Interfaces/Storage/IFileStorageService.cs
    Interfaces/Repositories/IUserRepository.cs IRoleRepository.cs (mở rộng)
    Models/Storage/FileUploadRequest.cs
    Models/Queries/RepositoryQueries.cs        mở rộng UserQuery hiện có
    Services/Users/UserService.cs
    Services/Users/UserManagementGuard.cs
    Services/Roles/RoleService.cs
    Mappings/UserMappings.cs
    Validators/Users/UpdateProfileValidator.cs validation profile và query
    Exceptions/FileUploadException.cs
    DependencyInjection.cs
  BookingCare.Infrastructure/
    Options/FileStorageOptions.cs
    Storage/LocalFileStorageService.cs
    Repositories/UserRepository.cs RoleRepository.cs
    DependencyInjection.cs
    Migrations/                               8 migration hiện có +designers/snapshot/.gitkeep
  BookingCare.API/
    Controllers/UsersController.cs RolesController.cs
    Extensions/AvatarStorageExtensions.cs
    Middlewares/ExceptionMiddleware.cs
    wwwroot/uploads/avatars/.gitkeep
    Program.cs appsettings.json
  BookingCare.Tests/
    UnitTests/Services/UserServiceTests.cs
    IntegrationTests/Users/UserManagementTests.cs
    IntegrationTests/Authentication/AuthTestFactory.cs
frontend/
  src/
    services/userService.js roleService.js
    hooks/useUsers.js useUserProfile.js useDebounce.js
    layouts/AdminLayout.jsx AccountLayout.jsx
    components/common/Modal.jsx ConfirmDialog.jsx Pagination.jsx
    components/user/
      ProfileForm.jsx AvatarUploader.jsx UserStatusBadge.jsx UserFilters.jsx
      EditUserModal.jsx ManageRolesModal.jsx
    pages/account/ProfilePage.jsx
    pages/admin/ManageUsersPage.jsx UserDetailPage.jsx AdminDashboard.jsx
    components/layout/Header.jsx
    routes/AppRoutes.jsx
    main.jsx user-management.css
    test/userManagement.test.jsx
  e2e/users.spec.js
  vite.config.js
scripts/
  Start-UserManagementE2E.ps1 Stop-UserManagementE2E.ps1
```

File mới: các file được liệt kê trên trừ các file mở rộng/sửa dưới đây; 6 tài liệu mới UserManagementDesign/UserManagementAPI/FileStorageDesign/FrontendUserManagement/Phase5Report/Phase5Verification.

File sửa: .gitignore; README; docs/BusinessRules, Security, DevelopmentGuide, Roadmap; Application/DependencyInjection, IUserRepository, IRoleRepository, RepositoryQueries; Infrastructure/DependencyInjection, UserRepository, RoleRepository, csproj; API/Program, appsettings, ExceptionMiddleware; Tests/AuthTestFactory; frontend/main, Header, AppRoutes, AdminDashboard, vite.config. AuthTestFactory chỉ thêm thư mục ảnh test biệt lập và storage override để fault injection.

Package trực tiếp thêm: SkiaSharp4.159.0 (MIT, native assets là phụ thuộc); không thêm package frontend. Không giữ ImageSharp từng đánh giá. Các DTO liên quan gom theo feature để tránh file vụn; tên điều chỉnh theo quy ước sẵn có, không tạo query/repository trùng mục đích. Không thêm RoleServiceTests file riêng; quy tắc Role được kiểm chứng qua SQL/API trong UserManagementTests, unit tests mới tập trung validation/mapping.

Workspace không có .git; git status báo “not a git repository”. Không reset/commit/push hoặc khởi tạo repo.

## C. User Management

USER01–06: GET/PUT users/me, POST/DELETE avatar; Role chỉ hiển thị. UserId lấy current principal, server kiểm tra eligibility và DTO chỉ có thông tin cần thiết.

USER07–17: Admin list/detail, keyword tên/Email/phone, RoleId, active/verified/locked/deleted, UTC date range; sort whitelist và tie-break Id, mặc định CreatedAt DESC/Id DESC. Count/Skip/Take/projection trong SQL, page mặc định10/tối đa100, không trả hash. Không tải toàn bảng để lọc.

USER18–23: sửa tên/phone, activate/deactivate/unlock/delete/restore. Delete không vật lý; giữ hồ sơ/history/email unique. Restore về inactive, không phục hồi token. Pending/Confirmed ở cả hai loại hồ sơ chặn deactivate/delete; không hủy lịch tự động.

Luồng React → service Fetch → Controller → Application Service/Guard → Repository → AppDbContext → SQL; response DTO/PagedResult về hook/state → render. UserMappings chỉ áp dụng field được phép; detached update tránh ghi đè security scalar.

## D. Role Management

USER24–29: đọc Roles từ DB, UserRole có thời điểm/người gán. Gán Doctor cần profile active/chưa xóa; Patient cần active; không tạo profile giai đoạn7. Duplicate trả409; khóa chung giúp hai request gán cùng Role có một thành công/một conflict.

Thu hồi giữ ít nhất một Role, cấm tự thu hồi Admin, kiểm tra Admin cuối và lịch hẹn tương ứng; không xóa hồ sơ. Thay Role và revoke toàn bộ family cùng UoW/transaction. JWT cũ bị SessionValidator từ chối. UI không cập nhật quyền từ form thay backend.

## E. File Storage

Application interface không có HTTP/framework. Infrastructure LocalFileStorage dùng Options, Stream có byte cap, đuôi/codec khớp, pixel cap trước decode, PNG encode từ pixels, <=512×512 và GUID CreateNew. Không tin Content-Type hoặc filename. Tối đa5 MiB, mặc định20 triệu pixel, chiều đầu vào<=12000.

User lock tuần tự hóa upload/remove, commit trước cleanup, kiểm tra URL còn được DB tham chiếu. Save rollback xác định thì dọn mới/giữ cũ; cleanup sau commit lỗi không làm mất URL mới. Commit outcome không chắc chắn giữ file để đối soát. Static chỉ scope avatar PNG, file thiếu404, nosniff. Ảnh công khai và có thể cache; không lưu tài liệu nhạy cảm.

Chi tiết config, MIT license/native assets, orientation và orphan: FileStorageDesign.md.

## F. API

Đủ16 endpoint và16 action Swagger được xác minh; danh sách, request/response/status/policy/error codes tại UserManagementAPI.md. Controller chỉ HTTP/conversion Stream và gọi service, không truy cập Repository/AppDbContext.

Profile authenticated; mọi list/detail/state/Role có AdminOnly và service recheck. HTTP400/401/403/404/409/413/415/500 được phân biệt. Không đổi behavior auth cũ, không trả rawexception/SQL/hash/token.

## G. Frontend

AdminLayout có sidebar/breadcrumb/brand và Header chung, menu mobile. AccountLayout dùng Outlet cho profile/password/sessions. ProfileForm controlled, AvatarUploader preview/cleanup/loading/error, Header sync sau backend success.

ManageUsersPage có query/filter/sort/page-size/server pagination, loading/empty/error. Detail Dynamic Route đọc ID và cancel request. EditUserModal tái dùng ProfileForm; ManageRolesModal hiển thị profiles/assigned metadata, confirm và cảnh báo revoke. ConfirmDialog native dialog với busy guard.

useUsers hủy request cũ; useDebounce400ms chỉ keyword; useUserProfile sync tên/avatar vào cùng AuthContext qua authRuntime, giữ roles xác thực. API service dùng apiClient cũ, FormData không tự set boundary, không storage tokens.

Không tạo module/route chưa có hoặc statistics giả. Responsive390px đã được kiểm tra sau sửa wrap Email dài.

## H. SOLID và Pattern thực tế

- SRP: UsersController nhận HTTP, UserService điều phối trạng thái, RoleService xử lý UserRoles, LocalFileStorage xử lý bytes/file; UserMappings không truy vấn SQL.
- OCP: thay IFileStorageService implementation không cần đổi UserService; AdminLayout/Outlet dùng cho module tiếp theo.
- LSP: storage trả URL thuộc managed scope, Delete idempotent với URL ngoài scope, lỗi decode/size có cùng contract; FakeStorage trong test mô phỏng fault có chủ đích.
- ISP: IUserService, IRoleService và IFileStorageService tách trách nhiệm, không mở generic physical CRUD cho User.
- DIP: Application chỉ biết abstraction, không AppDbContext/SkiaSharp/IFormFile.
- Repository: SearchManagementAsync projection và HasPendingAppointmentsAsync là truy vấn SQL, không quyết định nghiệp vụ hoặc SaveChanges.
- UoW: service lưu và commit; revocation ExecuteUpdate nằm trong cùng transaction, fault injection xác minh rollback.
- DI: User/Role/Guard scoped, persistence cùng AppDbContext; storage singleton không phụ thuộc scoped, đăng ký tại Infrastructure. Không BuildServiceProvider/service locator trong business code.
- Options: FileStorageOptions bind cấu hình, kiểm tra ranh giới lúc resolve; API Composition Root gọi đăng ký và static middleware.

## I. Transaction và Security

Administration Exclusive lock → User locks actor/target tăng dần → recheck actor → count/decision/write/revoke → Save/Commit. Khóa SQL transaction auto-release khi kết thúc. Auth vẫn chỉ giữ một User lock, không đảo thứ tự global.

Đếm Admin đủ active/verified/chưa xóa/không lockout. Kiểm thử Count/Protect và cross-deactivate/cross-remove bằng scope/request độc lập trên SQL thực. Cơ chế bảo vệ thao tác giai đoạn5, không đảm bảo mọi Admin luôn đăng nhập được khi lockout hoặc lỗi vận hành.

Test refresh chạy đồng thời với Role/deactivate xác minh không còn active family. Save failure sau revocation xác minh user/role và family đều rollback. Mass assignment chỉ whitelist, không log nhạy cảm. Không nhận userId cho ownership profile hoặc đường dẫn xóa file từ client.

Giai đoạn9 phải áp dụng cùng khóa User và recheck eligibility trước tạo lịch; hiện không triển khai dịch vụ đó. Avatar/upload và SQL không có distributed transaction; commit outcome unknown cần đối soát.

## J. Testing

| Hạng mục | Kết quả cuối |
|---|---|
| Backend restore/build Debug | Thành công,0 warning/error |
| Backend build Release | Thành công,0 warning/error |
| Backend total | 270 Passed,0 Failed,0 Skipped |
| Backend SQL Server thực | 227 |
| Backend không SQL | 43 |
| Theo namespace | 23 UnitTests +247 IntegrationTests (20 trong số này là DI/model không SQL) |
| Test mới giai đoạn5 | 46 SQL +4 unit;220 test cũ tiếp tục đạt |
| npm ci/audit | Thành công,0 vulnerabilities |
| Frontend build/lint | Thành công,lint sạch |
| Vitest | 34 Passed,0 Failed,0 Skipped;5 files |
| Playwright | 8 Passed,0 Failed,0 Skipped;24.5s |
| Health/Swagger | 200 và16 action User/Role mới |

SQL final DB: BookingCareDB_Tests_612bd216806f4a0a803c4ccdbd4bcdb3.
E2E final DB: BookingCareDB_Tests_b120a2cf3c7e4239bff5430bfb27b0b2.
TRX ở backend/TestResults/Phase5/phase5-final.trx; bằng chứng gọn Phase5Verification.txt.

46 SQL test mới gồm profile ownership/whitelist/validation, query/filter/sort/page/projection, state/restore/revocation, Role constraints, cross-admin concurrency, duplicate assignment, last eligible Admin count, Pending appointment guard, refresh races, rollback, JPG/PNG/WEBP decode/resize/static, invalid size/format/traversal/pixel, concurrent avatars và storage/DB/cleanup failures.

Hai E2E mới gom tám luồng yêu cầu: profile/header, avatar/reload/mobile, admin search/detail/edit, deactivate → reject user, delete/filter/restore/activate, assignRole → reject oldsession → login newpermissions, self protection409 và direct Patient API403. Sáu E2E Authentication cũ chạy hồi quy. E2E dùng SQL/API/SMTP collector/Chromium thật, không mock API.

Các lần đầu có lỗi test deserialize PagedResult, static missing-image401, mẫu PNG hỏng, locator trùng và tràn Email mobile; đã sửa và chạy lại đạt. Có lần khởi chạy chồng dịch vụ khiến API cũ giữ cổng; đã xác định/dừng đúng process, thêm guard cổng bận và chạy cuối trên một môi trường thống nhất.

Chưa kiểm thử Internet SMTP, production Linux/native assets, penetration/load/distributed stress, mất điện/network ngay COMMIT thực hoặc mọi tổ hợp lỗi/cancellation. Fault injection chứng minh rollback trong SQL nhưng không thay chứng minh toàn bộ failure modes production. Không tuyên bố đã chạy riêng từng dòng trong checklist nếu không có test tương ứng.

## K. Database

19 bảng nghiệp vụ,8 migration giữ nguyên, không pending model changes. So sánh SHA25618 protected files (migration/designers/snapshot/schema script):0 thay đổi. Thư mục migration có thêm .gitkeep sẵn có nên tổng18 file, không phải18 migration.

SQL chính còn __EFMigrationsHistory và sysdiagrams của SSMS (tạo ngày08/12/2026); bỏ cả hai khi đếm business tables. Không xóa/thay bảng trợ giúp người dùng.9 user chính vẫn inactive, không phát sinh user test mới ở database chính. Không sửa schema hoặc tự cleanup.

## L. Sử dụng

README có lệnh chạy backend/frontend, bootstrap Admin chủ động bằng Email mới và password tự đặt, cấu hình FileStorage, Swagger Bearer và backend/Frontend/E2E tests có guard. Không có tài khoản Admin mặc định.

User đăng nhập → Hồ sơ để sửa tên/phone/avatar; Admin → /admin/users để filter/sửa/trạng thái/Role. Tài khoản deleted phải Restore → Activate riêng. Role change buộc đăng nhập lại. Doctor/Patient profiles thiếu cần chờ giai đoạn7, không có nút tạo profile giả.

scripts/Start-UserManagementE2E.ps1 chỉ tạo môi trường giả trên database GUID, không triển khai production; Stop script dừng PID/command-line đã ghi, giữ database/artifacts. Start và Stop cần cùng quyền Windows.

## M. Quyết định kỹ thuật và giới hạn

1. Mở rộng UserQuery có sẵn bằng init properties, thêm projection read method để không phá SearchAsync cũ; giữ API query keyword ánh xạ Term. Ưu điểm tương thích, nhược điểm query có cả property cũ và mới, tài liệu chỉ rõ phạm vi.
2. Global SQL applock cho toàn bộ quản trị rồi account locks tăng dần: dễ kiểm chứng/chống race; tuần tự hóa giảm throughput, phù hợp monolith hiện tại. Tương lai chỉ thu hẹp sau stress test.
3. Recheck actor sau chờ lock để request đã xác thực trước đó không dùng quyền vừa bị thu hồi; không thay SessionValidator.
4. CountAdmin dùng eligibility hiện có; lockout auth không lấy global nên có giới hạn đã ghi, không tuyên bố bảo vệ availability tuyệt đối.
5. Deactivate cũng revoke reset token để không giữ link cũ sau khôi phục; cùng transaction, không tạo schema.
6. Gán Patient yêu cầu profile active (Doctor active/chưa xóa); HasDoctorProfile/HasPatientProfile ở detail chỉ biểu thị tồn tại, backend còn kiểm tra eligibility. UI có thể cần đọc lỗi backend khi profile tồn tại nhưng inactive.
7. Output thống nhất PNG và GUID URL, giữ tỷ lệ không phóng lớn, bỏ metadata; đơn giản static allowlist nhưng PNG có thể lớn hơn JPEG. Không giữ animation/EXIF orientation, giới hạn trình bày đã ghi.
8. 5 MiB file và6 MiB multipart để có overhead;20 triệu input pixels/12000 mỗi chiều, giới hạn trước decode. Chưa có worker cách ly decode hoặc load test tài nguyên.
9. Khóa User bao gồm bước xử lý ảnh để tuần tự hóa rõ ràng; giữ transaction lâu hơn, cần đo tải nếu tăng người dùng.
10. Commit outcome unknown giữ file mới, không xóa theo giả định; có thể orphan, cần đối soát. Không thêm background scheduler trái phạm vi.
11. Public avatar cache1 ngày, GUID đổi khi upload; không thể thu hồi bản đã cache/đã tải. Không dùng cho dữ liệu y tế riêng tư.
12. Native dialog thay modal library, component reusable, không package frontend mới; hỗ trợ các browser hiện đại đã kiểm thử Chromium, chưa browser matrix.
13. UTC date filter hai đầu bao gồm, UI date-end23:59:59.999Z; collation SQL quyết định accent/case, không thay DB collation.
14. Giữ CSRF giai đoạn4 cho auth cookie endpoints; User/Role dùng Bearer header, không thêm cookie identity hoặc auth module mới.
15. Không sao chép Header trong AdminLayout; kế thừa Header chung chứa account/avatar, layout chỉ thêm sidebar/breadcrumb/content.
16. SkiaSharp MIT đã kiểm tra, bản NuGet không cảnh báo advisory lúc restore; native Linux chưa kiểm chứng. Không giữ dependency yêu cầu khóa giấy phép Release.
17. File DTO/validator gom theo feature để dễ theo dõi, reuse ProfileForm cho profile/modal, không component/detail modal trùng lặp.
18. Không có Git metadata: chỉ kiểm tra filesystem/build/tests và schema baseline, không thể báo git diff/commit sạch.
19. Tài liệu/bằng chứng giai đoạn4 giữ nguyên như lịch sử, README/Roadmap cập nhật trạng thái hiện hành. Không chuyển giai đoạn6.

