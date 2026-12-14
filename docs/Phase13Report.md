# Giai đoạn 13 — Audit Log Management

Ngày 11/12/2026, GMT+7. Đã hoàn thiện mã nguồn trong phạm vi 50 chức năng, hai API GET và giao diện Admin. Dừng sau giai đoạn 13.

## A. Tổng quan

Audit ghi nhận hoạt động xác thực, thay đổi nghiệp vụ và sự kiện bảo mật được chọn. Không thu thập toàn bộ request hoặc nội dung khám bệnh/Chat.

| Mức kiểm chứng | Trạng thái |
|---|---|
| Mã nguồn | Đã triển khai |
| Unit, fake, ChangeTracker, metadata và DI | Đã chạy, đạt |
| Metadata SQL Server | Đã kiểm tra bằng SELECT |
| SQL ghi dữ liệu, transaction, identity và concurrency | Chưa kiểm chứng thực |
| Fullstack có đăng nhập và dữ liệu thật | Chưa kiểm chứng |

Không đánh đồng transaction giả hoặc preview UI với SQL/fullstack thật.

## B. Cấu trúc mã nguồn

- Application: AuditActions/AuditEntityNames, AuditOptions, AuditModels, AuditContracts, Audit DTO/query, IAuditLogService; các service AuditFieldPolicy, AuditDataSanitizer, AuditEventBuffer, AuditLogWriter và AuditLogService.
- Infrastructure: AuditEntryCollector, AuditSaveChangesInterceptor, SystemAuditContext, AuditFailureStore; mở rộng AuditLogRepository, EntityRepository, AppDbContext, UnitOfWork và DI.
- API: CorrelationIdMiddleware, AuditContextMiddleware, AuditLogContextProvider, AuditSecurityGate, AuditLogsController, Program và appsettings.
- Frontend: auditLogService, hai custom hook, constants/utils, AuditLogPage, Filters/Table/Status/DetailModal/DiffViewer, CSS, route và menu Admin.
- Tests: sáu suite backend Auditing, hai file frontend AuditApi/AuditManagement và Preview-AuditUI.mjs.

## C. Entity Audit

Collector chỉ theo dõi entity và scalar đã được allowlist. Có Created/Updated/Deleted, SoftDeleted/Restored, Activated/Deactivated; không ghi timestamp tự động hoặc Navigation graph.

UserRole có action RoleAssigned/RoleRemoved và composite ID. Appointment có Created/StatusChanged/Cancelled/Rescheduled, không thay AppointmentStatusHistories. Review moderation dùng Describe để chọn Approved/Rejected/Hidden/Published thay action generic, không thêm log trùng.

Tạo schedule kèm slots tổng hợp SlotCount, còn block/unblock ghi theo slot cụ thể. Notification chỉ ghi việc tạo thông báo nghiệp vụ được chọn, bỏ NewMessage/read/dispatch/retry. Conversation chỉ có metadata tạo/trạng thái, không từng Message/member preference/typing/presence/receipt.

| Chức năng | Cơ chế thực hiện |
|---|---|
| AUDIT01–06 | Auth/Token/AccountSecurity semantic events và failure middleware |
| AUDIT07–13 | User state, lockout, restore và UserRole collector |
| AUDIT14–19 | Doctor/Patient/Specialty/DoctorSpecialty allowlist và tên trường đổi |
| AUDIT20 | Schedule aggregate và TimeSlot metadata |
| AUDIT21–24 | Appointment created/status/cancel/reschedule cùng transaction |
| AUDIT25 | Review rating/moderation/deletion/restore và reply markers |
| AUDIT26 | Notification business creation, loại các thao tác gây nhiều noise |
| AUDIT27–30 | Failure được chọn, token replay/lockout và kết quả nghiệp vụ |
| AUDIT31–40 | List/detail, tìm kiếm/lọc, phân trang và sắp xếp |
| AUDIT41–45 | Admin guard, hai GET, append-only và sanitization hai chiều |
| AUDIT46–50 | Phân công event, correlation/context, transaction và EntityId |

Các mã giao nhau dùng chung cơ chế, không tạo nhiều log giống nhau để đủ số lượng.

## D. Authentication và Security Audit

Register dùng Describe trên User. LoginSucceeded/RefreshSucceeded ghi trong transaction hiện có với actor đã xác minh. Logout/LogoutAll/SessionRevoked ghi trước commit cùng token revoke. PasswordResetRequested/Completed và PasswordChanged không chứa password/token/email/family ID.

Token replay ghi event thất bại trong transaction thu hồi family; middleware không thêm RefreshFailed trùng. Account lockout ghi action riêng trên thay đổi LockoutEnd. Không thay logic refresh rotation, generic auth errors, session revocation hoặc email verification.

Failure được chọn gồm login/refresh401; Admin401/403; Chat/Appointment403/404 với principal xác thực; mutation quản trị/lịch hẹn409. Private404 là truy cập không thành công, không tự khẳng định đó là tấn công.

Failure ghi sau rollback, context mới, StatusCode thực và safe reason. Lỗi ghi failure chỉ technical log sạch, không đổi kết quả xác thực. Gate giới hạn10/action+IP/phút,200tổng/phút,2048keys; suppression count được báo theo lũy thừa2 và lúc chuyển cửa sổ. Không phải IDS hoặc bảo đảm lưu mọi failed request.

## E. Middleware và request context

Thứ tự:
Correlation -> Audit wrapper -> Hub token/origin security -> Exception -> Routing/CORS/static/Swagger -> Authentication -> RateLimiter -> Authorization -> AuthCsrf -> endpoint.

Correlation có trước exception handler, dùng TraceId/GUIDN do server, bỏ header client, đưa vào logging scope và response header. Audit wrapper đứng ngoài authorization để thấy kết quả từ chối trước controller. Actor được đọc lúc tạo event sau authentication, không chụp sớm.

IP lấy Connection, không tin X-Forwarded-For tùy ý. UserAgent chỉ giữ product/version nhận diện được. Route pattern được chuẩn hóa leading slash, bỏ query và thay segment không được phép. System context có actor/HTTP metadata null và correlation theo scope, không giả Admin.

StatusCode của business audit thường null vì chưa biết response cuối. Không giả200, không sửa log sau response hoặc thêm bản trùng chỉ để bổ sung HTTP status.

## F. Interceptor

Timestamp interceptor chạy trước audit. Capture giữ changed scalar/tên trường đổi trong bộ nhớ. Sau Save, CompleteSave đọc key thật và refresh cả FK temporary sau database fixup; từ chối temporary/null/0/âm. Composite ID ví dụ UserId:10|RoleId:2.

Writer thêm AuditLog, UoW save lần hai trong cùng transaction. Interceptor không gọi SaveChanges đệ quy. AuditLog được loại khỏi capture và không được Modified/Deleted qua interceptor.

Detached Update qua repository có OriginalUnavailable và OldValues=null. Hai luồng cập nhật thông tin User chuyển sang tracked load trước Apply. OriginalValues vẫn là snapshot lúc query, không mặc nhiên là trạng thái SQL tại UPDATE. Custom Attach/raw SQL ngoài protocol cần xử lý riêng.

## G. Transaction và chống trùng

UoW Save tự mở transaction khi audit bật và service chưa mở. Save business -> resolve IDs -> Add/Save audit -> commit nếu chính Save sở hữu transaction. Existing transaction không nested hoặc commit hộ.

Commit có thể flush explicit audit chờ sau ExecuteUpdate nhưng vẫn từ chối business changes chưa Save. Audit bắt buộc lỗi thì Abort, rollback, clear tracker/buffer/descriptions và không tái dùng scope.

RollbackConfirmed và unknown-commit policy của Chat giữ nguyên, tránh xóa file có thể đã được tham chiếu. Commit mất phản hồi không chứng minh rollback chắc chắn.

Một owner cho mỗi event: collector/entity, service/semantic override, middleware/failure. Correlation không là dedup key. Unchanged Save và timestamp không tạo bản trùng; token replay không thêm RefreshFailed. Không có unique audit dedup/outbox nên không bảo đảm exactly-once qua retry/crash khác request.

## H. Bảo mật dữ liệu

Allowlist theo entity, typed scalar/enum, depth4 và16384UTF8bytes. Snapshot lỗi/quá giới hạn trả {_omitted:true}, không cắt JSON. Dữ liệu cá nhân/Review chỉ lưu tên trường đổi; không password/token/medicalreason/Chat/filepath/binary.

Ghi và đọc đều sanitize, không sửa dữ liệu lịch sử. Detail query dùng CASE/LEN hạn chế JSON lớn trước tải; list không snapshots/UserAgent/IP. Historical action/entity/ID/correlation không hợp lệ bị ẩn hoặc Unknown.

Tên actor là tên hiện tại; deleted user có label, null actor không mặc định System. React render text, không raw HTML hoặc JSON lỗi.

Append-only ở Application/EF không chống DBA/raw SQL tuyệt đối. Không có DB permissions/hash chain/chứng nhận tuân thủ mới. Không retention hoặc xóa audit tự động.

## I. API

Đúng hai GET:
- /api/admin/audit-logs
- /api/admin/audit-logs/{id:long}

AdminOnly và current Admin guard. List PagedResult mặc định20/max100, keyword<=100; lọc actor/action/entity/EntityId/ngày/outcome/correlation. Sort CreatedAt/Id cùng ASC hoặc DESC trước paging, query parameterized, không N+1/fulltext snapshot.

Ngày lọc theo Việt Nam UTC+7, bao gồm ngày kết thúc bằng cận trên exclusive. ID bigint truyền string. Detail JSON string/null đã sanitize, không User graph. Status200/400/401/403/404/429/500, no-store, ProblemDetails an toàn. Không API ghi/export/clear. Xem AuditLogAPI.md.

## J. Frontend

Admin /admin/audit-logs, lazy page, filter/table/pagination và detail modal. Keyword debounce400ms; đổi filter reset page, abort request cũ và bỏ response lỗi thời. Detail chỉ fetch sau click, cleanup khi đóng/đổi account/unmount. Không persistent cache/global AuditContext.

Diff phân biệt thêm/đổi/bỏ/không đổi bằng label; null không bịa giá trị; JSON lỗi không raw fallback; giới hạn vùng hiển thị. Correlation button áp dụng filter list, không endpoint trace mới. Long ID giữ string, giờ Asia/Ho_Chi_Minh, responsive vùng table riêng.

## K. Structured Logging

Dùng ILogger và scope hiện có, không thêm Serilog/package/file sink/monitoring. Technical log chỉ loại lỗi/correlation/suppression count, không exception message/stack/body/token/SQL parameter.

AuditOptions mặc định bật audit và hai category. Startup cảnh báo khi tắt toàn bộ/category. Host smoke đặt Audit__Enabled=false riêng tiến trình cùng worker/emailfalse; không đổi appsettings mặc định hoặc giả kiểm chứng persistence.

## L. SOLID và Design Pattern

SRP: accessor metadata, collector diff, sanitizer privacy, writer Add, UoW transaction, service query, UI components. OCP: field policy/action descriptions mở rộng mà không serialize graph. ISP/LSP: append/read repo không có Update/Delete. DIP: Application không EF/HttpContext/SQL implementation.

EventBuffer tách writer để tránh vòng DbContext -> interceptor -> repository. Constructor injection, composition callbacks tại DI; không service locator nghiệp vụ. Giữ Repository/UoW/DTO/Options/Interceptor/Middleware, không CQRS/MediatR/microservice.

## M. Testing

| Kiểm tra | Kết quả |
|---|---|
| Backend Release build | Đạt,0warning/0error |
| Safe backend tests | 633/633,0failed,0skipped trong filter an toàn |
| Audit cases |109case so với mốc524 |
| Backend nhóm |613UnitTests +20metadata/DI có sẵn |
| Frontend |215/215,25files;26case Audit |
| Frontend build/lint |Đạt;lint0warning |
| EF pending model |Không thay đổi |
| Protected hashes |18/18không đổi |
| Swagger |Đúng2paths/2GET |
| Unauthenticated GET |Cả2trả401 và correlation header |
| Health |Healthy |
| Mock UI preview |Detail/diff/correlation/Patient403, mobile/desktop không tràn, không runtime error |

Default filter loại SQL integration; SqlServerFact/Theory vẫn always-Skip. 0skipped trong bộ safe không có nghĩa SQL tests đã chạy.

Transaction test dùng DbConnection/DbTransaction giả và suppressed Save trong RAM. Auth fake kiểm tra semantic stage/rotation/revoke call order. ToQueryString không thực thi SQL. Preview intercept toàn bộAPI/auth/Hub, không login/database thật.

Các lỗi phát hiện và sửa: generated FK snapshot; Commit không save business ngầm; decimal extreme; bounded historical projection; UserAgent; leading slash của route context. 57case Audit ban đầu đã qua trước bổ sung các test mới.

Frontend regression vẫn có warning duplicate React key20 từ fixture ScheduleManagement cũ; tests đạt, lint/build không warning. Không che warning thành kết quả sạch tuyệt đối.

SQL writes/transaction/identity/race và authenticated fullstack chưa chạy vì chưa có dữ liệu thử được phép. Không tạo DBtest hoặc audit giả để hoàn thành báo cáo.

## N. Database và dung lượng

SELECT xác nhận19bảng nghiệp vụ,8migration; AuditLogs16columns,EntityName nullable đúng model hiện có. Action/Entity/Correlation100chars,IP45,UA/path500,method10,JSONnvarcharMAX. Hai index UserId+CreatedAt và EntityName+EntityId; PK và FK User NO_ACTION giữ nguyên.

AuditRows0,Messages0,Appointments0 tại lượt đọc sau smoke. Không schema/index/column/migration/seed/data writes, reset/drop/container/backup/SQLite/package/browser mới. Không dọn DB/privatefiles/log/dependencies/artifacts, không file logging mới.

Workspace hiện đã có Git repository; thông tin “chưa Git” ở báo cáo cũ là lịch sử. Không stage/commit/reset/push.

JS base497.35kB/gzip140.94; Audit lazy10.03/3.59; CSS20.67/5.40. Không tăng artificial chunk threshold. Audit sẽ tăng theo thao tác, cần quản trị dung lượng riêng, không tự retention.

## O. Hướng dẫn sử dụng

Backend:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```
Frontend:
```powershell
cd frontend
npm.cmd run dev
```

Backend5000/frontend5173. Dùng Admin hiện có, không có mật khẩu mặc định mới hoặc bootstrap tự động. Login có thể ghi audit nên không là smoke chỉ đọc.

Menu Nhật ký hoạt động -> chọn actor/action/entity/ngày/kết quả -> Xem chi tiết -> Xem hoạt động cùng Request. Tên actor là hiện tại; StatusCode null không có nghĩa nghiệp vụ thất bại.

14luồng manual theo prompt, **chưa chạy fullstack**, cần dữ liệu được phép:
1. Login thành công -> LoginSucceeded.
2. Một lần login sai account thử được phép -> LoginFailed.
3. Admin deactivate user -> actor/old/new.
4. Đổi tên chuyên khoa -> allowlist diff.
5. Đổi phí bác sĩ -> metadata.
6. Block/unblock slot -> exact slot ID.
7. Chuyển trạng thái Appointment -> histories và audit.
8. Kiểm duyệt Review -> status, không comment/reply.
9. Chat denied -> safe security metadata.
10. Filters/page/date/ascending.
11. Correlation nối nhiều entity.
12. Patient/Doctor API403.
13. Không API sửa/xóa audit.
14. Rollback nghiệp vụ và failure audit độc lập.

Không tự tạo hoặc dọn dữ liệu để chạy. Lệnh safe trong TestingGuide. Host smoke riêng có Audit__Enabled=false, không dùng tắt audit để thực hiện mutation nghiệp vụ.

## P. Thay đổi tại các module trước

| Module/file | Mục đích |
|---|---|
| AuthService | Registered/AccountLockout descriptions, LoginSucceeded trong transaction |
| TokenService | Refresh/Replay/Logout/LogoutAll/Revoke events, giữ rotation |
| AccountSecurityService | ResetRequested/Completed/PasswordChanged, không secrets |
| ReviewModerationService | Semantic action thay generic, giữ policy/rating |
| UserService | Hai update thông tin dùng tracking để giữ original |
| EntityRepository/AppDbContext | Detached original marker trong RAM, không column |
| UnitOfWork | Audit atomic flush, implicit transaction, rollback discard, giữ Chat compensation |
| AuditLogRepository/interface/query | Bounded projection/query/detail/correlation, append-only |
| Application/Infrastructure DI | Scoped buffer/writer/collector, không cycle |
| Program/appsettings/context | Options/middleware/correlation/failure gate |
| Frontend main/routes/AdminLayout | CSS/lazy route/menu/breadcrumb |
| Các file Audit mới | Chỉ đọc, không wrapper/framework/cache mới |

Safe regression các module trước nằm trong633/215. Chưa authenticated/SQL/fullstack regression. Không đổi state machine Appointment, Review moderation, Chat rules, LastAdmin, CORS/JWT/CSRF/Hub protocol. Worker/email vẫn tắt.

Một phần mã Audit đã có trước lượt tiếp tục; Git diff hiện tại không đại diện toàn bộ giai đoạn13 từ đầu.

## Q. Quyết định và giới hạn

- Success audit bắt buộc cùng transaction; disabled options là ngoại lệ cấu hình có cảnh báo.
- ID/FK hoàn thiện sau Save, chưa là bằng chứng SQL thực.
- Failure context độc lập, timeout3s; DBdown có thể mất failure audit.
- Allowlist hai chiều; tên trường nhạy cảm, UserAgent product/version thay raw.
- Không exactly-once qua retry/crash do thiếu dedup constraint/outbox.
- IsSuccess khác HTTP status; không sửa log sau response.
- Ngày Audit cố định Vietnam UTC+7; đổi timezone cần đồng bộ API/UI.
- Detached original không biết được đánh dấu; custom Attach/raw SQL ngoài protocol không tự được capture.
- Token ExecuteUpdate có semantic event; notification read chủ đích bỏ; applock không snapshot.
- Append-only không tamper-proof DBA, không medical/legal compliance claim.
- Không audit mọi Chat message/worker poll; flood cap có event drop và technical count.
- Không retention/export/dashboard/service mới; dung lượng tăng cần quyết định quản trị.
- Actor name hiện tại; null actor không đủ chứng minh System.
- SQL transaction/fullstack cần dữ liệu được người dùng chỉ định, không tạo DBtest làm đường tắt.

Thiết kế: AuditLogManagementDesign.md, AuditLogAPI.md, AuditInterceptorDesign.md, AuditSecurityDesign.md, FrontendAuditLogManagement.md. Bằng chứng: Phase13Verification.txt.

Chưa triển khai Dashboard & Statistics giai đoạn14.
