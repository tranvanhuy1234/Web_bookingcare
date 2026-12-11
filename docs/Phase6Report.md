> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo giai đoạn6 — Specialty Management

## A. Tổng quan

Đã triển khai23 chức năng SPE01–SPE23 cho Public/Admin, đủ12 API mới, frontend kết nối SQL Server qua Backend thật và quản lý ảnh riêng trong dịch vụ storage hiện có.

SPE01–18: list/detail/create/update/delete/restore/activate/deactivate/search Name/Slug/filter/sort/page/image upload/replace/remove/doctor counts. SPE19–23: public list/search/detail theoSlug, Homepage tối đa8 chuyên khoa, count bác sĩ đủ điều kiện hoạt động.

Giữ Authentication không yêu cầu Email verification, User Management16 API và avatar. Không triển khai Doctor/Patient/Appointment Management, không gán bác sĩ bằng API mới, không đặt lịch hoặc thống kê giả. Không đổi19 bảng/Entity/Configuration/Enum/index/migration.

## B. Cấu trúc mã nguồn và thay đổi

Cây phần bổ sung thực tế (các phần hiện có giữ nguyên):
```text
backend/
  BookingCare.Application/
    Common/SlugGenerator.cs
    DTOs/Specialties/SpecialtyDtos.cs
    Interfaces/Common/ISlugGenerator.cs
    Interfaces/Services/ISpecialtyService.cs
    Models/Queries/SpecialtyQueryParams.cs
    Services/Specialties/SpecialtyService.cs
    Mappings/SpecialtyMappings.cs
    Validators/Specialties/SpecialtyValidator.cs
  BookingCare.Infrastructure/
    Repositories/SpecialtyRepository.cs         mở rộng repository hiện có
    Storage/LocalFileStorageService.cs          mở rộng category
    Options/FileStorageOptions.cs              thêm profile ảnh Specialty
  BookingCare.API/
    Controllers/SpecialtiesController.cs
    Controllers/AdminSpecialtiesController.cs
    wwwroot/uploads/specialties/.gitkeep
  BookingCare.Tests/
    UnitTests/Common/SlugGeneratorTests.cs
    IntegrationTests/Specialties/SpecialtyManagementTests.cs
frontend/
  src/
    services/specialtyService.js
    hooks/useSpecialties.js                     public/admin dùng chung implementation
    hooks/useSpecialtyDetail.js
    components/specialty/
      SpecialtyCard.jsx SpecialtyList.jsx SpecialtySection.jsx SpecialtyFilters.jsx
      SpecialtyStatusBadge.jsx SpecialtyFormModal.jsx SpecialtyImageUploader.jsx
      SpecialtyActions.jsx
    pages/public/SpecialtiesPage.jsx SpecialtyDetailPage.jsx
    pages/admin/ManageSpecialtiesPage.jsx AdminSpecialtyDetailPage.jsx
    test/SpecialtyManagement.test.jsx
    specialties.css
  e2e/specialties.spec.js
docs/
  SpecialtyManagementDesign.md SpecialtyManagementAPI.md
  FrontendSpecialtyManagement.md Phase6Report.md Phase6Verification.txt
```

File mới chính là các file feature/tests/docs trên, trừ3 Infrastructure file được ghi rõ mở rộng. Không tạo repository/file storage/button/modal/pagination trùng lặp. Không tạo SpecialtyServiceTests riêng chỉ để đủ tên file: unit mới kiểm tra slug/validation/mapping, nghiệp vụ service được kiểm chứng qua API/DI/SQL thật trong SpecialtyManagementTests.

File đã sửa:
- Application: DependencyInjection.cs, Interfaces/Repositories/ISpecialtyRepository.cs, Interfaces/Storage/IFileStorageService.cs, Models/Storage/FileUploadRequest.cs, Exceptions/FileUploadException.cs.
- Infrastructure: Repositories/SpecialtyRepository.cs, Storage/LocalFileStorageService.cs, Options/FileStorageOptions.cs.
- API: Extensions/AvatarStorageExtensions.cs (phục vụ cả2 profile), Middlewares/ExceptionMiddleware.cs, appsettings.json.
- Tests: IntegrationTests/Authentication/AuthTestFactory.cs để cô lập thư mục ảnh Specialty và giữ storage fault injection.
- Frontend: main.jsx, routes/AppRoutes.jsx, layouts/AdminLayout.jsx, components/layout/Header.jsx, pages/public/HomePage.jsx, components/common/Pagination.jsx, vite.config.js.
- scripts/Start-UserManagementE2E.ps1: thêm thư mục ảnh Specialty test riêng, tái sử dụng runner có guard.
- .gitignore, README, docs/FileStorageDesign, BusinessRules, Architecture, Security, Roadmap.

Không thêm package/project. Tận dụng SkiaSharp4.159.0, EF10.0.15, .NET10, React/Vite/Fetch và bộ test hiện có. DTO/query/validator gom theo feature, Create/Edit dùng chung modal để tránh logic trùng.

Workspace không có .git; git status báo not a git repository. Không reset/commit/push hoặc khởi tạo Git, không ghi đè .env người dùng.

## C. Specialty Management và luồng dữ liệu

React controlled form/query → specialtyService.js → apiClient → Controller → SpecialtyService → Repository/Storage → UoW/AppDbContext → SQL Server. DTO/PagedResult quay về hook/state để render.

Create chỉ Name/Description, default active/chưa xóa/ImageUrl=null. UnitOfWork và interceptor quản lý identity/audit. Không cần bác sĩ hoặc ảnh để tạo/kích hoạt.

Update re-read tracking sau khóa, whitelist Name/Description; giữ Slug/ImageUrl/status/relations. Deleted phải Restore trước. Filter/search/sort/page tại SQL, keyword<=100, page1/10/max100, stable Id tie-break. Public chỉ active/chưa xóa; Admin default chưa xóa, có filter deleted rõ ràng. Empty/out-of-range page trả items rỗng/count chính xác theo thời điểm truy vấn.

Deactivate/delete chặn dữ liệu liên quan; restore inactive, activate riêng. Không xóa vật lý hoặc sửa Doctor/link/Appointment. Public detail inactive/deleted/missing trả404 chung.

## D. Slug

ISlugGenerator stateless: Unicode FormD, bỏ dấu, đ/Đ→d, lowercase invariant, nhóm ký tự ngoài a-z/0-9→-, trim-, giới hạn150, reject rỗng.

Service kiểm tra Name và cấp hậu tố trong catalog lock: slug,slug-2,..., tối đa1000 candidate. Cả Name/Slug đã xóa vẫn reserved. Update tên không đổi Slug, public URL cũ tiếp tục hoạt động; không tạo slug history/redirect table.

Unique constraint vẫn là hàng rào cuối. Exact mapping SqlException2601/2627 + index Name/Slug phân biệt hai error code. Không retry SaveChanges sau abort vì UoW không cho reuse context; không retry exception khác hoặc vô hạn. Catalog lock tránh tranh chấp giữa writer giai đoạn6; collision do writer ngoài quy ước trả409 cho request/scope mới. Đây là lựa chọn đồng bộ thay cho retry trên trạng thái tracker không an toàn.

## E. DoctorCount

Dùng DoctorSpecialties→Doctors→Users→UserRoles→Roles. Public DoctorCount/Admin ActiveDoctorCount đếm distinct DoctorId khi link active, Doctor active/chưa xóa, User active/chưa xóa, tồn tại Role Doctor. Không yêu cầu IsEmailVerified, không loại vì LockoutEnd tạm thời.

Admin DoctorCount gồm toàn bộ liên kết, kể cả không còn đủ điều kiện public. Correlated COUNT/EXISTS trong SQL projection, không N+1/count riêng từng item, không tải Doctor/User graph/hash hoặc thêm cột/bảng statistics.

0 bác sĩ vẫn hiển thị chuyên khoa active. Không kiểm tra lịch trống hoặc khẳng định có thể đặt lịch ngay. Chỉ kiểm tra/đếm dữ liệu, không triển khai Doctor Service.

## F. File Storage

FileUploadRequest thêm FileCategory mặc định Avatar, server SpecialtyService chọn Specialty; client không gửi folder/path. Existing interface/avatar call giữ nguyên; overload delete theo category cho scope ảnh chuyên khoa.

LocalFileStorageService dùng2 cấu hình/profile cùng engine SkiaSharp: avatar512×512; Specialty5 MiB/1200×800/default20 triệu input pixels, mỗi chiều input<=12000. Validate byte thực/extension/codec/pixel, decode thành pixels, PNG re-encode bỏ metadata, GUID CreateNew. Không tin MIME/name, không SVG/executable/traversal.

Static chỉ2 scope ảnh GUID.png/PNG, nosniff, không directory browsing, missing404. Cấu hình tương đối content root, file ảnh Git ignore. Ảnh public/cache1 ngày, không cho dữ liệu sức khỏe riêng tư.

Upload/remove/state cùng lock Specialty. Save/rollback chắc chắn thì dọn file mới/giữ cũ; commit outcome unknown giữ file để reconciliation. Sau commit cleanup lỗi chỉ log an toàn/giữ URL mới, không giả rollback. Soft-delete giữ ảnh cho restore. Reference check bao gồm deleted records trước khi xóa file cũ; URL ngẫu nhiên không tái sử dụng.

Toàn bộ tests avatar cũ trong328 backend và E2E profile vẫn đạt. Các giới hạn EXIF orientation, orphan khi crash/unknown commit và native Linux được giữ, không quảng cáo distributed filesystem/SQL atomicity.

## G. API

12 endpoint trong SpecialtyManagementAPI.md:
- Public GET /api/specialties và GET /api/specialties/{slug}.
- Admin base /api/admin/specialties: GET list, GET/{id}, POST, PUT/{id}, DELETE/{id}, PATCH/{id}/activate, /deactivate, /restore, POST/{id}/image, DELETE/{id}/image.

Swagger xác minh đủ12 action. Public AllowAnonymous có chủ đích, AdminOnly cho cả10 Admin action và service kiểm tra lại actor. Guest401, Patient/Doctor403, Admin chưa verified vẫn được phép nếu phiên hợp lệ. Không thay token lifetimes/claims hoặc tạo auth mới.

POST metadata201 + Location, PUT200, mutations204, upload200ImageUrl. Validation400, unauthorized401, forbidden403, missing404, duplicate/biz409, too-large413, unsupported415, unexpected500 an toàn. FileUploadException mở rộng ErrorCode giữ default avatar, Specialty có mã riêng; không trả SQL/stack/physical path.

Query shared contract reuse pagination; cờ Admin không bao giờ mở rộng public visibility. Public/Admin response riêng, không entity graph/navigation vòng lặp.

## H. Frontend

Homepage SpecialtySection lấy<=8 theo NameASC từ API; empty/error cô lập, không hard-code chuyên khoa. Header/public Navigation và Admin sidebar/breadcrumb thêm Chuyên khoa, không module giả.

SpecialtyCard/List: image fallback/error, name wrap, accessible link Slug/count đúng. SpecialtiesPage: search debounce400ms, sort/page/loading/error/empty, server query. Public detail dùng Slug/useParams,404 rõ, plain Description và count không phải slot.

ManageSpecialtiesPage: filter active/deleted, sorting, pagination, totals/active counts, action theo trạng thái. Edit lấy full detail trước form để không làm mất Description từ summary thiếu trường. Detail Admin có status/audit/counts/image và actions.

SpecialtyFormModal dùng chung Create/Edit: Name/Description, counter, slug preview/currentreadonly, optional image. Tách metadata và image; partial success giữ Id/khóa metadata, retry chỉ upload. Không tự lặp Create hoặc xóa record bù lỗi ảnh.

SpecialtyImageUploader: byte/extension preview sơ bộ, ObjectURL revoke, FormData/boundary browser, ref chống gửi trùng, remove ConfirmDialog. Chỉ báo thành công sau API. UI409 hiển thị lý do bác sĩ/lịch hẹn.

useSpecialties/useAdminSpecialties cùng implementation, useSpecialtyDetail phân biệt Admin/Public; AbortController/signal check/cleanup Strict Mode và debounce chỉ keyword. Pagination reuse thêm itemLabel, mặc định tài khoản không đổi; Specialty truyền chuyên khoa. Không localStorage token/ảnh, không Circular Import.

## I. SOLID và Design Pattern thực tế

- SRP: controller chuyển HTTP/Stream; SpecialtyService điều phối quy tắc; SpecialtyRepository SQL; SlugGenerator thuần; LocalFileStorage decode/file; hooks query; JSX hiển thị.
- OCP: ISlugGenerator và IFileStorageService cho phép thay implementation; storage thêm profile thay hệ thống thứ hai, AdminLayout dùng lại.
- LSP: Avatar default contract giữ nguyên, category-specific real implementation không xóa chéo; fake storage chỉ fault injection có chủ đích trong test.
- ISP: ISpecialtyService/ISpecialtyRepository/ISlugGenerator/Storage tách trách nhiệm, không interface toàn hệ thống.
- DIP: Service không biết AppDbContext/SqlException/SkiaSharp/IFormFile, repository phân loại unique qua abstraction.
- Repository: SearchPublic/AdminAsync là IQueryable nội bộ, chỉ trả materialized DTO/PagedResult. Không Save.
- UoW: lock/check/write/save/commit do service, SQL revocation/transactions nền tảng giữ nguyên. Sau lỗi không reuse tracker.
- DI: SpecialtyService scoped, SlugGenerator singleton stateless, storage singleton không scoped dependency; reuse repository registration hiện có.
- Options: FileStorageOptions quản lý2 profile, startup kiểm tra ranh giới; không đường dẫn máy developer hard-code.
- Manual Mapping: chỉ2 field edit; projection tránh entity graph và accidental sensitive fields.

## J. Business Rules

Public active/chưa xóa,0 bác sĩ hợp lệ. DoctorCount theo điều kiện đã nêu, không Email verification/slot availability.
Deactivate/delete kiểm tra đủ active doctors và Appointment Pending/Confirmed; không tự hủy/vô hiệu hóa liên quan.
Soft-delete giữ Name/Slug/ảnh/relations/history, không Remove/RemoveRange.
Restore về inactive, không tự kích hoạt Doctor/link/User hoặc tạo Schedule/Appointment.
Deleted không sửa hoặc upload/remove ảnh trước restore.
Bác sĩ đủ điều kiện là chuyên môn/tài khoản đang active/Role Doctor/link active, không đồng nhất với temporary login lockout.
Giai đoạn7/9 phải tiếp tục quy ước khóa Specialty và recheck state trong transaction trước tạo/chuyển quan hệ hoặc Appointment.

## K. Transaction và Concurrency

Create: transaction + catalog lock, kiểm tra Name/Slug + unique index. Update: catalog→Specialty lock, đọc tracking mới và scalar whitelist. State/image: Specialty lock. Không mở transaction cho read; các transaction mutation có mục đích serialize kiểm tra và ghi khi không có RowVersion.

Hai create cùng Name một201/một409; hai Name khác cùng Slug cấp hậu tố khác nhau. Update/state/image dùng cùng specialty lock tránh lost graph state; thứ tự SQL lock quyết định winner, không hứa theo client clicktime. Unique ngoài quy ước trả đúng index error, không retry DB Save trên UoW đã invalidate.

Upload cùng delete: nếu upload trước thì delete giữ ImageUrl/file; nếu delete trước upload409. Concurrent uploads giữ final reference tồn tại, dọn ảnh cũ sau commit. Fault injection SQL xác minh rollback preserves old URL, cleanup fail giữ URL mới, storage fail không lưu trạng thái dở.

Không tuyên bố giải quyết writer ngoài khóa hoặc các module7/9 chưa tồn tại. Không có optimistic conflict token mới hoặc distributed transaction/background cleanup. Khóa có timeout10s; lỗi bất ngờ fail closed và log loại lỗi an toàn.

## L. Testing

| Hạng mục | Kết quả cuối |
|---|---|
| Baseline backend/frontend build | Thành công |
| dotnet restore | Thành công |
| Debug build | 0 warning/error |
| Release build | 0 warning/error |
| Backend Debug toàn bộ | 328 Passed,0 Failed,0 Skipped |
| Backend Release toàn bộ | 328 Passed,0 Failed,0 Skipped;73s |
| Phân loại namespace | 36 UnitTests,292 IntegrationTests |
| SQL Server thực | 272;20 DI/model tests khác nằm trong IntegrationTests namespace |
| Không SQL | 56 |
| Test giai đoạn6 mới | 14 unit +43 SQL |
| npm ci/audit | Thành công,0 vulnerabilities |
| Frontend build/lint | Thành công,lint sạch |
| Vitest | 43 Passed,0 Failed,0 Skipped;7 files |
| E2E | 10 Passed,0 Failed,0 Skipped;37.9s |
| Health/Public API | 200/200 |
| Swagger | 12 Specialty action mới |

Release test DB BookingCareDB_Tests_82d3544d587a42ec8ca4c34cbdb4a1ef.
E2E DB BookingCareDB_Tests_0274c13748144d7fa2bd88fa73c111e8.
TRX backend/TestResults/Phase6/phase6-release.trx; bằng chứng gọn Phase6Verification.txt.

43 SQL test mới kiểm tra API authorization tất cả10 routes, public visibility, create/update whitelist, slug/name duplicates/candidate, exact SQL index mapping, soft delete/restore/status, query/sort/page,9 biến thể DoctorCount, Pending/Confirmed guard, JPG/JPEG/PNG/WEBP, invalid files, image lifecycle, concurrent image/delete, SQL/storage/cleanup fault compensation. Các avatar/auth/user tests cũ tiếp tục đạt trên trạng thái Email không bắt buộc.

Hai Specialty E2E bao phủ11 luồng yêu cầu: tạo+ảnh, homepage public/detail/search/mobile, update giữSlug, deactivate404, Doctor guard409, delete/filter/restore/activate, image replace/remove, Patient403 và Register→Login không verification.8 E2E cũ hồi quy Auth/User Management. SQL fixture Doctor/link chỉ tạo trong test DB có prefix guard, không API Doctor mới.

Lỗi đã phát hiện/sửa: projection positional-record không dịch được SQL khi lọc member, chuyển detail projection sang member-init; assertion concurrent-create cần phân biệt sameName/sameSlug; jsdom dialog mock cần open để kiểm tra visibility; locator textarea Edit cần role name; sqlcmd cần -I (QUOTED_IDENTIFIER) vì filtered indexes. Nhãn Pagination tài khoản được tham số hóa cho Specialty. Tất cả lỗi trên đã chạy lại đạt.

Chưa kiểm thử production deployment, Internet SMTP, load/penetration/distributed stress, native Linux/browser matrix ngoài Chromium hoặc mất điện đúng COMMIT. Fault injection không thay thế mọi failure mode thực tế; future cross-module race được ghi rõ. Không khẳng định từng dòng checklist đều có test độc lập; các case gộp theo cùng quy tắc và các giới hạn nêu trên.

## M. Database

Giữ19 bảng nghiệp vụ/8 migration. No pending model changes.18 protected migration/designer/snapshot/schema files SHA256 không đổi. Không đổi Entity/Configuration/Enum/index/PK/FK, không DoctorCount/IsFeatured/DisplayOrder/hierarchy hoặc RowVersion mới.

Mã hiện có đúng Specialty100/Slug150/Description2000/ImageUrl500 và DoctorSpecialty có IsActive, nên không cần thay schema. Hai helper tables __EFMigrationsHistory/sysdiagrams không tính business19.

Đọc kiểm chứng BookingCareDB chính:9 Users đều inactive (sự cố giai đoạn4 đã xử lý trước),0 Specialties. Không có fake Specialty/Doctor/Appointment được tạo trong DB chính, không cleanup/drop/reset. Test DB và artifacts được giữ để review.

Không có vấn đề schema mới cần phê duyệt; giới hạn phối hợp giai đoạn7/9 nằm ở ứng dụng, không tự thêm migration.

## N. Hướng dẫn sử dụng

Backend/Frontend chạy như README/AuthDevelopmentGuide. Đăng nhập Admin đã có hoặc bootstrap chủ động bằng Email mới và password tự đặt, không tài khoản production mặc định.

Admin→Chuyên khoa→Thêm Name/Description và ảnh tùy chọn→Lưu. Nếu ảnh lỗi, thông tin đã lưu; thử upload lại hoặc mở detail. Sửa tên giữ URL Slug. Các thao tác state dùng confirm; dữ liệu liên quan bị chặn hiển thị lỗi rõ. Delete→lọc Đã xóa→Restore inactive→Activate để public.

Guest mở / hoặc /specialties, chọn card→/specialties/{slug}. Không cần token/Email verification. /admin/specialties và /admin/specialties/{id} có role guard. Không có đặt lịch hoặc Doctor listing giả.

Swagger http://localhost:5000/swagger:2 Public GET không token,10 Admin dùng Bearer/session; xem SpecialtyManagementAPI.md cho payload/status. Local .env hiện có giữ nguyên; Vite proxy thêm /uploads/specialties hoặc resolver API origin cho base URL tuyệt đối.

Kiểm thử: tạo database GUID chưa tồn tại có prefix BookingCareDB_Tests_ qua env như README, dotnet test; frontend npm ci/build/lint/test. Start-UserManagementE2E.ps1 tái sử dụng môi trường giả có guard/SMTP/API/Vite; cần sqlcmd khi chạy Specialty E2E và cùng quyền Windows khi Start/Stop. Không trỏ test vào BookingCareDB chính.

## O. Quyết định kỹ thuật

1. Reuse một SpecialtyQueryParams cho chung search/sort/page, cờ Admin bỏ qua hoàn toàn ở public; giảm model trùng nhưng public Swagger có thể thể hiện field không áp dụng, tài liệu nêu rõ.
2. DTO/validator/form gom theo feature thay nhiều file nhỏ hoặc2 modal sao chép; rõ responsibility và giảm duplicate logic. Admin detail DTO dùng init properties để EF dịch member filters trước projection.
3. Catalog applock thay retry Save sau unique failure: đơn giản/quyết định hậu tố nhất quán, giảm throughput create/rename; SQL index vẫn bảo vệ external writes. Candidate loop bounded1000, external conflict trả409 và scope mới.
4. Update/state/image dùng Specialty lock vì schema không có RowVersion; tuần tự hóa trong giai đoạn6, không trả optimistic409 chỉ vì cùng sửa hợp lệ. Future modules cần tham gia, không tự hứa khóa hết.
5. Service reuse UserManagementGuard recheck Admin; không auth module mới hoặc verified condition. Authorization bắt đầu request vẫn không phải hủy mọi công việc đã bắt đầu khi actor đổi quyền.
6. Public count bỏ lockout/verification theo chuyên môn, Admin total và active tách biệt; distinct+EXISTS tránh đếm trùng multirole. Không tính slot availability.
7. OutputPNG/resize giữ tỷ lệ, không phóng lớn, CSS3:2; PNG có thể lớn hơnJPEG nhưng whitelist/static đơn giản. Native Linux và EXIF orientation chưa bổ sung, không thư viện mới.
8. Category mặc định Avatar giữ backward compatibility, delete overload theo category và2 scope server-configured; test doubles có default forwarding chỉ phục vụ fault injection, production implementation giới hạn đúng profile.
9. Transaction bao gồm decode/file write để serialize ảnh và delete; dễ kiểm chứng nhưng giữ lock lâu hơn, cần load test nếu tăng tải. Unknown commit giữ file để đối soát, có thể orphan, không background scheduler trái phạm vi.
10. Soft-delete bảo toàn ảnh public; người biết URL hoặc đã cache vẫn có thể xem ảnh, không mô tả là xóa dữ liệu cá nhân.
11. Metadata201/200 và image200 là2 request, partial success giữId và retry upload riêng; user có thể cần thêm thao tác nhưng không tạo duplicate hoặc che lỗi.
12. Pagination thêm itemLabel default để reuse cho User/Specialty; các component common khác giữ nguyên. Query cleanup bằng AbortController, không Redux/Axios/package mới.
13. Chỉ title/card/count thật từ API;0 bác sĩ vẫn hợp lệ, homepage maximum8 dùng list API có sẵn, không featured/order/newendpoint hoặc nội dung giả production.
14. E2E Doctor fixture dùng sqlcmd -I, prefix guard+numeric IDs, test DB độc lập; không triển khai Doctor API chỉ để test. Fixture cần SQL tooling Windows và không đại diện production seed.
15. Git metadata không có nên không báo git diff sạch/commit; dùng build/tests/source checks/hash schema. Dừng ở giai đoạn6, không tự chuyển giai đoạn7.

