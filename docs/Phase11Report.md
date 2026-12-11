# Báo cáo giai đoạn11 — Review & Rating

Ngày:10/12/2026. Dừng ở giai đoạn11; chưa triển khai giai đoạn12.

## A. Tổng quan và mức hoàn thành

Đã triển khai mã nguồn50chức năng REV01–REV50 và20REST endpoint: Patient tạo/sửa/soft-delete/restore, Admin kiểm duyệt, Doctor phản hồi, Public review ẩn danh/rating và Doctor sorting. Không có chức năng trong ma trận bị bỏ trống về mã nguồn.

| Mức | Kết quả |
|---|---|
| Mã nguồn |50chức năng/20API đã triển khai |
| Unit/fake/metadata/DI | Backend425/425, frontend151/151 |
| SQL Server chỉ đọc | Metadata; Doctor sort4request trên tập rỗng |
| SQL ghi/transaction/aggregate có dữ liệu/concurrency | Not Run/Not Verified |
| Concurrent HTTP requests | Not Run |
| Fullstack với dữ liệu thật | Not Run |
| Browser UI-only mock | Đạt create/approve/public/reply/editPending; không thay fullstack |

Không tuyên bố nghiệp vụ quan trọng đã được kiểm chứng đầy đủ trên SQL thật chỉ từ fake. Các giới hạn ở mụcL/P. Không tạo fake data để đổi Not Verified thành Passed.

| Mã | Chức năng | Triển khai |
|---|---|---|
|REV01|Điều kiện đánh giá|Eligibility + write recheck|
|REV02|1–5sao|ReviewValidation/StarRating|
|REV03|Nhận xét|Nullable comment2000|
|REV04|Gửi|CreateReviewAsync/Pending|
|REV05|Xem riêng|GetMyReviewByIdAsync|
|REV06|Danh sách riêng|GetMyReviewsAsync|
|REV07|Sửa điểm|PUT Patient|
|REV08|Sửa nhận xét|PUT Patient|
|REV09|Xóa mềm|DELETE + version|
|REV10|Gửi lại Rejected|PUT changed->Pending|
|REV11|Đánh giá lại sau xóa|POST restore cùng bản ghi|
|REV12|Xem trạng thái|DTO/status badge|
|REV13|Lý do reject/hide|Private Patient/Admin DTO|
|REV14|Xem phản hồi|ReviewReply|
|REV15|Thông báo kiểm duyệt|System/Patient|
|REV16|Doctor list|Scoped Published|
|REV17|Doctor detail|Scoped Published|
|REV18|Điểm trung bình|Summary API|
|REV19|Tổng số|COUNT aggregate|
|REV20|Phân bố sao|Conditional COUNT|
|REV21|Tạo reply|POST reply|
|REV22|Sửa reply|PUT reply|
|REV23|Xóa reply|DELETE reply|
|REV24|Lọc sao|Server filter|
|REV25|Lọc reply|HasReply|
|REV26|Sort/page Doctor review|Whitelist/order/page|
|REV27|Thông báo Doctor|NewReview first-publication marker|
|REV28|Admin list|Scoped admin query|
|REV29|Admin detail|AdminReviewDto|
|REV30|Pending queue|ModerationStatus filter|
|REV31|Approve|Pending->Published|
|REV32|Reject|Pending->Rejected|
|REV33|Reason reject|Required500|
|REV34|Hide|Published->Hidden|
|REV35|Publish lại|Hidden->Published|
|REV36|Reason hide|Required500|
|REV37|Tìm Patient/Doctor|Admin Keyword|
|REV38|Filter moderation|Admin status|
|REV39|Filter sao|Admin rating|
|REV40|Filter ngày|CreatedAt clinicUTC range|
|REV41|Admin sort/page|Stable Id tie-break|
|REV42|Public review|DoctorReviewsSection/DTO riêng|
|REV43|Public AVG|Public summary|
|REV44|Public count|Public summary|
|REV45|Public distribution|Public summary|
|REV46|Public filter sao|Server query|
|REV47|Public sorting|CreatedAt/Rating|
|REV48|Public reply|Published ReviewReply|
|REV49|DoctorCard rating|DoctorDto projection|
|REV50|Doctor sort rating|SQL order trước page|

## B. Cấu trúc mã nguồn thực tế

```text
backend/BookingCare.Application/
  DTOs/Reviews/ReviewDtos.cs
  Models/Queries/ReviewQueryParams.cs
  Interfaces/Services/IReviewService.cs
  Interfaces/Persistence/IReviewPersistenceErrors.cs
  Services/Reviews/
    ReviewAccess.cs, ReviewService.cs, ReviewModerationService.cs
    ReviewReplyService.cs, RatingService.cs, ReviewNotificationHandler.cs
    ReviewModerationPolicy.cs, ReviewVersion.cs, ReviewValidation.cs, ReviewMappings.cs
backend/BookingCare.Infrastructure/
  Persistence/ReviewPersistenceErrors.cs
  Repositories/ReviewRepository.cs, DoctorRepository.cs [mở rộng]
  Data/Interceptors/AuditableEntityInterceptor.cs [Review timestamp]
backend/BookingCare.API/
  Models/ReviewListQuery.cs
  Controllers/PatientReviewsController.cs, DoctorReviewsController.cs
  Controllers/AdminReviewsController.cs, PublicReviewsController.cs
backend/BookingCare.Tests/UnitTests/Reviews/
  ReviewHarness.cs, ReviewServiceTests.cs, ReviewModerationReplyTests.cs
  ReviewRatingMetadataTests.cs, ReviewNotificationTests.cs
frontend/src/
  components/review/
    StarRating.jsx, RatingDisplay.jsx, RatingSummary.jsx, RatingDistribution.jsx
    ReviewForm.jsx, ReviewCard.jsx, ReviewList.jsx, ReviewTable.jsx
    ReviewFilters.jsx, ReviewStatusBadge.jsx, ReviewReply.jsx, ReplyForm.jsx
    CreateReviewModal.jsx, EditReviewModal.jsx, ReviewModerationModal.jsx
    ReviewListPage.jsx, ReviewDetailPage.jsx, DoctorReviewsSection.jsx
    AppointmentReviewPanel.jsx
  pages/patient/MyReviewsPage.jsx, PatientReviewDetailPage.jsx
  pages/doctor/DoctorReviewsPage.jsx, DoctorReviewDetailPage.jsx
  pages/admin/ManageReviewsPage.jsx, AdminReviewDetailPage.jsx
  hooks/useReviewQueries.js, services/reviewService.js
  constants/reviewStatus.js, utils/ratingUtils.js, reviews.css
  test/ReviewManagement.test.jsx, ReviewApi.test.js, ReviewDoctorIntegration.test.jsx
scripts/Preview-ReviewUI.mjs
```

Các file chỉnh ở module trước liệt kê mụcO. Không cài package/NuGet/browser mới; giữ phiên bản và package-lock. Interface có thể tập trung nhiều hợp đồng cùng module trong một file, page wrapper tái dùng component chung; không tạo file chỉ để đủ cây thư mục.

## C. Backend

ReviewService điều kiện/ownership/CRUD/restore/read; ReviewModerationService state/interest/decision; ReviewReplyService quản lý một reply; RatingService kiểm tra doctor public hoặc scope cá nhân rồi gọi summary.

ReviewAccess dùng UserManagementGuard/role/profile, transaction/khóa, re-read/version, save/notification/commit và rollback/error mapping. ReviewModerationPolicy thuần stateless chỉ state; ReviewValidation chuẩn hóa/kiểm tra dữ liệu; ReviewMappings tách Patient/Doctor/Admin. Repository encapsulate LINQ/SQL/DTO projection, không IQueryable ra Application hoặc tự SaveChanges.

DI: services/access/handler/creator/repository/UoW scoped; policy/persistence error classifier stateless singleton; TimeProvider tái dùng. Không circular dependency. Controller typed response có schema Swagger. Domain không đổi, Application không EF/HTTP/SignalR implementation.

## D. Business logic

Completed đúng Patient mới create; User/session/role/profile hoạt động, không email verification. Không đòi Doctor hiện còn nhận lịch/public hoặc áp toàn bộ booking eligibility. No review->Pending mới; existing undeleted409; deleted->reuse ID/CreatedAt.

Changed rating/comment từ Pending/Published/Rejected về Pending, clear decision/reply. Trim whitespace comment thànhnull. No-op không timestamp/save/notification. Hidden không sửa thường. Soft-delete giữ state/history; restore Hidden giữ Hidden và quyết định, reset reply; restore loại khác Pending/resetdecision. Không có review-history/version table.

Doctor chỉ Published/own/chưa xóa; POST không overwrite; PUT/DELETE requireexisting; noop reply không save; update/delete không thông báo mới. Không đụng Appointment status/fee/slot occupancy. Admin không viết lại nội dung, role chồng vẫn phải tránh xung đột lợi ích.

## E. State machine

Pending->Published approve, Pending->Rejected reason, Published->Hidden reason, Hidden->Published publish. Patient edit cho phép Pending/Published/Rejected->Pending khi thay đổi thực sự. Không Rejected->Published hoặc Published->Rejected trực tiếp, không Hidden->Pending thông thường, không kiểm duyệt deleted. IsDeleted độc lập.

UI hiển thị badge/read-only trạng thái; không optimistic publish. Admin xem nội dung/version trước xác nhận. Không tự duyệt điểm cao hoặc chặn điểm thấp. Cảnh báo chính sách kiểm duyệt công bằng; chưa có máy phát hiện động cơ kiểm duyệt/PHI.

## F. Rating và LINQ

ReviewRepository.SummaryQuery dùng Published/!deleted/Completed -> GroupBy DoctorId -> Average(double?) + Count + conditional Counts1..5. Tất cả summary trong một SQL statement; emptygroup->average null/count0. Không ToList reviews để average, không5queries hoặc summary/card.

DoctorDto thêm AverageRating/TotalReviews; projection correlated aggregates trên appointment/review, giữ fields cũ. Order rating: rated trước, average raw theo chiều, countDESC, idASC. ReviewCount: rated trước, count theo chiều, idASC. Filter trước order trước Skip/Take, không sort trong trang. Name/Fee/Experience/CreatedAt vẫn còn; aliases consultationFee/experienceYears. Whitelist, không SQL string input.

Ví dụ20x5+6x4+2x3+1x2+1x1=133/30=4.4333..., UI4,4. Count/distribution toàn bộ tập eligible, không dựa page10. Query translation đã kiểm tra; tính đúng với dữ liệu thật chưa kiểm chứng vì Reviews=0. Xem RatingDesign.md.

## G. Transaction và concurrency

Tất cả Review writes dùng Administration -> Appointment -> User locks tăng dần, trong transaction hiện có. Re-read Review gồm deleted dưới khóa trước expect/rules/write. Unique IX_Reviews_AppointmentId không filtered bảo vệ một bản ghi kể cả deleted. Hai create/restore tuần tự: chỉ một thành công, request sau existing409; lớp unique cuối map đúng constraint.

ExpectedVersion SHA256hex64 của nội dung/reply/decision/delete/timestamps/IDs, binary length-prefix/null-aware, DateTime ticks. Không token auth. Stale409 trước đổi trạng thái, không ghi đè. Touch/interceptor riêng Review giữ UpdatedAt tăng ít nhất1tick khi clock bằng/lùi; frozen-clock event test đạt. Các entity khác không thay policy. Đây vẫn là phiên bản dẫn xuất, không SQL RowVersion; writer ngoài khóa/timestamp convention hoặc ABA out-of-band có thể vượt bảo vệ.

Changed Review Save đầu -> optional notification draft -> Save cuối -> Commit một lần. No-op commit không Save. Không nestedtransaction/networklock. UoW cleanup/invalidate giữ như cũ. Notification/save lỗi không commit; fake tests kiểm tra orchestration/rollback, chưa chứng minh SQL rollback/unique/lock/deadlock/concurrent HTTP thực tế.

## H. Notification integration

Approval PatientSystem + DoctorNewReview đầu; reject/hide/publish/replyCreate PatientSystem. No PendingDoctorNotice, no Admin broadcast, no email; System/NewReview không nằm eligible email và creator setNotRequired ngay.

Patient key id/kind/postsave-version/user; Doctor key FirstPublished:id:doctoruser cố định qua các lần duyệt. Scopedset + transaction deduplock + unique index cũ. Key<200, không nội dung/health. Distinct legitimate transitions thay version/timestamp; cùng event cùng key. Doctor marker không xác nhận đã nhận SignalR hay đọc.

Review.NotificationHandler gọi creator trong cùng UoW; failure rollback; SignalR do worker cũ sau commit, chỉ notificationId. Review.Patient/Doctor reference+reviewId string điều hướng đúng role liên quan. User cùng2vai trò nhận một notice ưu tiên Patient. Historical notice có thể dẫn404 sau hidden/deleted; REST không trả private review. Không có hub/worker mới, mặc định workers/emailOFF.

## I. API

Đủ20endpoint ở ReviewManagementAPI.md: Patient6, Doctor6, Admin6, Public2. Private Authorize và serviceownership; AdminOnly/conflictinterest; publicDoctor eligibility. DTO write whitelist; DELETE X-Expected-Version; GET paged/filter/sort/date theo clinic timezone. POST201 mới/200restore; reply201; update/moderate200; delete204. ProblemDetails 400/401/403/404/409 theo business code, unknown500generic. Không trả entity graph, DBconstraint/stack/secret.

Swagger20actions đã kiểm tra, DoctorDto schema có averageRating/totalReviews; PublicReviewDto schema không có Patient/Appointment/internal moderation fields.

## J. Frontend

StarRating native radio nguyên1..5/null mặc định, chọn không submit; formcounter/required/lock/privacy. RatingDisplay/summary/meter no0sao/NaN, dữ liệu server. Patient create/restore từ Completed detail, myreviews/detail/edit/delete/reason. Doctor summary/list/detail/reply. Admin list lọc/search/deleted/date/sort, detail và confirmation đúng state/version, reasonReject/Hide. Public section ẩn danh/reply/filter/page; DoctorCard enrichedDTO, không query/card.

useReviewQueries tái dùng list/detail hooks cũ: AbortSignal, debounce400ms, stale response/StrictMode cleanup, resetpage; page detail keyedid. 409 đóng dialog/reload/không tự approve mới. Doctor404 không tiếp tục hiện cache. Auth/Notification provider cũ remount khi User/sid đổi; mutation guard chặn navigate từ component đã unmount.

Các nav/layout có Review, không mở Chat. Khi sửa link có lỗi đọc file chưa chờ hoàn tất làm DoctorLayout trống; đã sửa helper chờ kết quả, khôi phục các liên kết doctor hiện dùng và thêm Review. Build, hồi quy và browserDoctor route đã kiểm tra sau sửa; không có Git để đối chiếu nguyên văn layout trước đó.

## K. SOLID và pattern

SRP: moderation không viết patient comment; reply không quản lý publication; RatingService không tính điểm từ list. OCP: policy/factory là điểm mở rộng state/template, không copy booking/auth. LSP: ReviewRepository giữ hợp đồng typed add/update/read, không mở physicaldelete. ISP: service interfaces Review/Moderation/Reply/Rating riêng. DIP: access/handler chỉ repository/UoW/creator abstractions; không DbContext/Hub trực tiếp.

Repository thực thi projection/aggregate/conditional scope, UoW sở hữu save/transaction, DI nối sharedcontext. State machine trong policy, DTO/mapping bảo vệ public privacy. Observer-style internal event handler được gọi đồng bộ trong transaction rồi notificationworker chuyển sự kiện sau commit; không tuyên bố có event bus/distributed delivery.

## L. Testing thực hiện

| Kiểm tra | Kết quả |
|---|---|
| Backend Release build | Thành công,0warning/0error |
| Backend default safe |425passed,0failed,0skipped |
| Backend unit namespace |405passed,0failed,0skipped |
| Case Review mới |108; baseline317default/297unit vẫn đạt |
| Frontend |151passed/18files,0failed;32case mới so119 |
| Frontend build/lint | Thành công, lint không cảnh báo |
| EF pending-model |No changes |
| Protected migration/SQL hashes |18files,0thay đổi |
| API startup/Health |5002tạm, worker/emailOFF;Healthy |
| Swagger |20Reviewactions, typedDTO schemas |
| Chưa JWT |18private401;2public404 với Doctor không tồn tại |
| Public Doctor rating/reviewCount |ASC/DESC200,0doctor/0item |
| Browser UI-only |4mockwrites qua create/approve/reply/edit, anonymous public,390/1440nooverflow,0runtime error |
| SQL business writes/constraint/locking/concurrency |Not Run/Not Verified |
| Authenticated fullstack/SignalR/SMTP thật |Not Run |

TRX ở backend/TestResults/Phase11/{phase11-default,phase11-unit,phase11-reviews}.trx. Default filters unit/metadata/DI, không chọn SQL integration: Skipped0 không có nghĩa SQL tests passed. SQL fixtures/SqlServerFact luônSkip/E2E launcher bị chặn giữ nguyên. Review metadata context tên MetadataOnly không mở connection/không tạoDB.

Test fake cover eligibility/status1..5/content/edit/reset/noop/delete/restoreHidden/version/interest/decision/reply/recipient/dedup/emailNotRequired/rollback. Query translation cover AVG/COUNT/GROUPBY/order-before-offset/ownership, không chứng minh dữ liệu/timing SQL. Browser preview mock cả auth/API/hub, không E2E thật. Lỗi phát triển jsdomshowModal/mock label/xunitwarning đã sửa trước finalpass.

## M. Database và dung lượng

Chỉ đọc xác nhận19bảng nghiệp vụ,8migration; Reviews=0,Appointments=0,Notifications=0. sysdiagrams và __EFMigrationsHistory có sẵn không tính vào19. Reviews14columns giữ nguyên; unique AppointmentId không filter, check Rating1..5/Status0..3, FKs Appointment/ModeratedByUser NO_ACTION. Không thêm column/rowversion/index/constraint, không migration; modelpending0 và18hashprotected không đổi.

Không tạoDBtest/container/SQLite/backup/fake rows/accounts.36DBtest cũ2019.25MB giữ nguyên, không dọn. Không thêm package hoặc tải browser; dùng .NET/EF/React/Vite/SignalR cũ. JS491.08kB/gzip138.89kB, CSS15.99kB/gzip4.42kB. Phase11TRX artifacts đo1,791,021bytes; không tự xóa bin/obj/dist/log/dependencies/source. Không Git init/reset/commit/push.

## N. Hướng dẫn sử dụng

```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
cd frontend
npm.cmd run dev
```

Giữ backend5000/frontend5173, .env/connection string cũ, chỉ chạy một backendinstance. Khởi động lại backend cũ để nạp code. Review không cần worker để CRUD/rating hoạt động. Notification workers/email mặc địnhOFF nên draftnotice chưa realtime/RESTvisible cho đến khi worker được người vận hành bật trên dữ liệu được phép; không bật email để thử Review.

Dùng tài khoản/credential người dùng đang quản lý, không có password/tài khoản thật trong tài liệu:
1. Patient: chọn lịch Completed được phép tại /patient/appointments/:id -> Đánh giá -> chủ động chọn1..5 -> optionalcomment -> gửiPending. /patient/reviews xem/reason/edit/delete; deleted đánh giá lại từ cùng appointment.
2. Admin /admin/reviews -> đọc currentcontent -> approve/rejectreason. Published hideReason, Hidden publish. Không tự kiểm duyệt Review của mình/hồ sơDoctor mình.409 phải tải lại và xem nội dung mới.
3. Doctor /doctor/reviews -> summary/filter/detail -> replycreate/edit/delete. Không công khai chẩn đoán/PII.
4. Guest /doctors/:id -> publishedanonymous/summary/distribution; /doctors sort Điểm đánh giá hoặc Số lượng đánh giá, filter cũ giữ nguyên.
5. Đọc/hide/edit làm tập published thay đổi; tải lại publicview để lấy summary chính thức. Không cập nhật pending vào rating.
6. Chỉ thử các luồng ghi/cạnh tranh trên lịch/tài khoản được người dùng cho phép. Nếu chưa có Completed, không chỉnhSQL/clock/épstatus; dùng nghiệp vụ lịch thật khi được phép.

```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
cd frontend
npm.cmd test
npm.cmd run build
npm.cmd run lint
```

Không cần DBtest. Preview UI-only: khi Vite đang chạy, node scripts/Preview-ReviewUI.mjs. Không chạy npm test:e2e/launcher bị chặn. Hướng dẫn15luồng thủ công gồm reject/resubmit/hide/restore/conflict/rating tại ReviewManagementDesign.md/API; SQL/concurrency/fullstack thật vẫn cần dữ liệu được phép và chưa thực hiện.

## O. Module trước đã chỉnh

| File/nhóm | Lý do/phạm vi |
|---|---|
| IReviewRepository/ReviewRepository | Workflow/context/projection/scope/search/summary; giữ legacy read |
| IDoctor DTO ProfileDtos.cs | Thêm public AverageRating/TotalReviews, không đổi entity |
| DoctorRepository/ProfileValidator | Correlated aggregate, whitelist rating/reviewCount/aliases; giữ eligibility/filter |
| DoctorsController | Typed response metadata, không thay business |
| AuditableEntityInterceptor | ChỉReview timestamp monotonic cho version/event identity; các entity khác giữ policy |
| NotificationContracts/Creator/TemplateFactory | Thêm review event path/template/emailNotRequired, giữ appointment path |
| Application/Infrastructure DependencyInjection | Scoped services, policy/error classifier |
| NotificationRulesTests.CaptureCreator | Thực thi contract mở rộng để hồi quy cũ |
| DoctorCard/DoctorFilters/DoctorDetailPage | Rating/display/sort/public section, không đổi booking |
| AppointmentDetail.jsx | Mount ReviewPanel chỉ PatientCompleted; wrapper PatientAppointmentDetailPage tái dùng |
| Layouts/AppRoutes/main/CSS |6protectedroutes/nav/styles |
| notificationRouteUtils | ReferenceReview/role-specific navigation |

AppointmentService/state machine/fee/slot occupancy/Auth/session/emailverification/NotificationDispatcher/Hub/workers và schema không viết lại. Không thêm IAppointmentRepository method/SQLlock mới; dùng khóa cũ. Không đụng tài khoản/dữ liệu test cũ. Hồi quy cuối bao toàn bộ baseline safe, không suy ra SQL integration cũ đạt.

## P. Quyết định và giới hạn

Version SHA256hex64 binary representation, không HMAC vì không phải credential. TimestampReview monotonic giúp phân biệt repeatedlogicalevents kể cả frozenclock; khóaSQL + unique mới là lớp đồng bộ, hash không tự tạo concurrency control. ABA/out-of-band writer/database behavior chưa kiểm chứng vẫn là giới hạn, không gọi cơ chế này RowVersion.

GlobalAdmin + Appointmentlock tái dùng để tránh đảo khóa với module cũ; an toàn đơn giản nhưng serialize mạnh. Doctor marker chống stage NewReview lặp qua reapproval, không xác nhận delivery; patientevent version phân biệt từng transition. Không moderation/history table, restoreHidden giữ quyết định gần nhất dù nội dung đã thay đổi; Admin phải xem lại version hiện tại.

Public luôn Bệnh nhân ẩn danh, khôngavatar/ID/healthmetadata. Không tự phát hiện PHI hoặc lý do kiểm duyệt thiên vị; warning/humanmoderation. Review text là plainReacttext, không richHTML/AI.

Một backendinstance; worker/realtime/email tiếp tục giới hạnPhase10, không exactly-once/distributedqueue. Historicalnotification có thể404 sau trạng thái mới. QueryCount/page và publicList/summary không hứa snapshot chung dưới cập nhật cạnh tranh; summary từng statement nhất quán. Correlatedsubqueries cần plan/performance profiling khi có dữ liệu được phép.

Chưa kiểm chứng SQL uniqueness/locks/rollback/aggregate có review/tie-break/concurrent HTTP, live JWTReviewAuthorization/SignalRđa-tab và fullstack thật. Không gửi emailReview và không chạy SMTP. Những kiểm chứng đó cần tài khoản/lịch/recipient được phép; không tạoDB hoặc dữ liệu giả để lách. Không có hạng mục mã nguồn bị chặn cần phê duyệt thêm; phần chưa xác nhận là môi trường/dữ liệu kiểm chứng thực tế. Dừng ở11, chưa làm12.
