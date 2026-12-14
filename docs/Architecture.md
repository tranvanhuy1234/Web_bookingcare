# Kiến trúc BookingCare

Các mục giai đoạn cũ ghi lại kiến trúc tại thời điểm triển khai. Các phần Audit Log giai đoạn13 và Dashboard giai đoạn14 ở cuối là cập nhật mới nhất; quy tắc transaction của Audit vẫn áp dụng.

BookingCare là monolith, một ASP.NET Core Web API và frontend React JavaScript. Giữ .NET 10, EF Core 10.0.15 và SQL Server.

## Chiều phụ thuộc

Domain độc lập với framework và project khác. Application chỉ reference Domain. Infrastructure reference Application/Domain. API reference Application/Infrastructure. Tests reference Domain/Application/API/Infrastructure để kiểm tra persistence. Không có vòng phụ thuộc.

## Domain

19 entity POCO, 7 enum giá trị số cố định, không có Data Annotation EF/SQL Server. BaseEntity<TKey> có Id, AuditableEntity<TKey> thêm CreatedAt/UpdatedAt, SoftDeletableEntity<TKey> thêm IsDeleted/DeletedAt. Chỉ kế thừa khi đúng dữ liệu đã duyệt.

UserRole, DoctorSpecialty, ConversationMember có composite key và không có Id. Message có EditedAt, không kế thừa lớp audit/soft delete làm xuất hiện UpdatedAt. History/AuditLog chỉ có CreatedAt hoặc ChangedAt theo thiết kế, không có UpdatedAt.

## Infrastructure

Data/AppDbContext dùng constructor DbContextOptions, có 19 DbSet, ApplyConfigurationsFromAssembly. Mỗi entity có một IEntityTypeConfiguration riêng trong Data/Configurations. Fluent API quản lý toàn bộ mapping, SQL types, required/null, indexes, check, rowversion và NoAction. AppDbContext không xử lý nghiệp vụ, authentication hoặc gọi repository.

Data/Seed/RoleSeed chỉ chứa ba role cố định; dữ liệu không có DateTime.Now hay giá trị ngẫu nhiên trong model seed.

Data/Interceptors/AuditableEntityInterceptor xử lý timestamp cả SaveChanges/SaveChangesAsync. Khi Added có CreatedAt thì gán DateTime.UtcNow; Modified giữ CreatedAt gốc, cập nhật UpdatedAt nếu entity có cột đó. Không tạo timestamp mới ngoài schema, không tự đổi EditedAt/ChangedAt/AssignedAt, không tạo audit log, không tự soft delete. Các mốc hệ thống khác do caller tương lai cung cấp UTC; SQL datetime2 không tự lưu timezone.

History/AuditLog không có UpdatedAt nên interceptor không biến chúng thành entity auditable có thể chỉnh sửa; chính sách append-only cần được Application và quyền SQL bảo vệ khi triển khai use case. Giai đoạn này không có endpoint sửa/xóa chúng.

## Dependency Injection

API/Program.cs là composition root và gọi AddApplication(), AddInfrastructure(builder.Configuration). Infrastructure đọc ConnectionStrings:DefaultConnection, đăng ký AppDbContext Scoped, SQL Server provider và migration assembly Infrastructure, cùng AuditableEntityInterceptor Scoped.

GetRequiredService trong callback cấu hình AddDbContext chỉ resolve interceptor tại composition root; business/domain không dùng Service Locator. Không singleton DbContext, không hard-code connection trong context, không bật sensitive data logging, không migrate tự động khi API khởi động.

API có design-time package EF Core Design private để local dotnet-ef 10.0.15 tạo migration qua startup API. Không thêm framework Identity hoặc design-time factory chứa connection string riêng.

## Lịch sử, concurrency và chat

Không dùng global query filter. Required navigation và soft delete có thể làm mất lịch hẹn cũ khỏi truy vấn; giai đoạn 3 cần predicate rõ ràng và kiểm soát quyền lịch sử.

Mọi FK NoAction. Ba bảng trung gian dùng composite key. Messages có alternate key (ConversationId,Id), dùng cho ReplyToMessage và LastReadMessage; không tạo index cùng cột trùng alternate key. FK người gửi đến ConversationMembers bảo đảm membership tồn tại. AddChat bổ sung FK vòng sau khi tạo đủ bảng; không multiple cascade paths.

RowVersion dùng cho lịch làm việc, slot, lịch hẹn. Filtered unique index bảo vệ các slot có Appointment Status 0,1,2,5; không tuyên bố rowversion giải quyết toàn bộ race condition. Xem BusinessRules.md.

## SOLID và phần việc sau

SRP: entity dữ liệu, configuration mapping, context persistence, interceptor timestamp, DI đăng ký. OCP: bổ sung configuration qua assembly scan. LSP: không ép join/append-only/message vào base không phù hợp. ISP: không tạo interface lớn hoặc repository interface chưa cần. DIP: Domain/Application độc lập EF; SQL Server ở Infrastructure.

Đã có Generic/Specific Repository và Unit of Work. Đã có ba Auth service, JWT/email phục vụ Authentication và AuthController. Chưa có CRUD/service nghiệp vụ các module khác; HealthController giữ nguyên, frontend có auth pages.


## Tầng truy cập dữ liệu giai đoạn 3

```mermaid
flowchart TD
    C[AuthController và controller tương lai] --> S[Auth services và service tương lai]
    S --> RI[Specific Repository Interface - Application]
    S --> UI[IUnitOfWork - Application]
    RI --> R[Repository Implementation - Infrastructure]
    UI --> U[UnitOfWork - Infrastructure]
    R --> DB[AppDbContext Scoped]
    U --> DB
    DB --> SQL[SQL Server]
```

17 specific interface/implementation độc lập; UnitOfWork không chứa repository hoặc IServiceProvider. Application không có dependency EF Core. Read models nằm trong Application/Models, không được map thành entity hoặc tạo migration.

IReadRepository/IAddRepository/IUpdateRepository/IWriteRepository tách theo khả năng. EntityRepository hỗ trợ thêm/sửa root, không xóa. AppendRepository chỉ thêm. AuditLog/AppointmentStatusHistory implementation không Update/Remove; Role/Statistics chỉ đọc. Generic CRUD không đăng ký open generic; generic read đăng ký đóng cho Role. Service tương lai inject specific interface phù hợp.

Toàn bộ repository và UoW dùng AddScoped, cùng scoped AppDbContext của DI hiện có. Không new/Dispose context trong repository/UoW, không BuildServiceProvider trong production registration. Thử resolve 17 repository và scope được kiểm tra tự động.

Read mặc định no-tracking; tracked update chủ động. Detached update chọn scalar field, không cập nhật graph. Query expression, projection, pagination và aggregate chạy tại SQL Server. Danh sách User/Doctor/Patient dùng read model không chứa hash. Public/deleted/history query có phạm vi rõ ràng thay cho global filter.

UoW SaveChanges tập trung; explicit commit không save ngầm, từ chối pending changes. Rollback/lỗi I/O dọn transaction, clear tracker và yêu cầu scope mới; cancellation không cắt cleanup, lỗi cleanup không che lỗi gốc. Không thêm execution retry strategy.

SOLID thực tế: QueryPaging chỉ phân trang (SRP); thêm specific repo không sửa IUnitOfWork (OCP); append-only không kế thừa CRUD rồi ném NotSupported (LSP); tách Add/Update/Read (ISP); service tương lai phụ thuộc interface Application thay vì EF implementation (DIP).

Chi tiết: RepositoryDesign.md, UnitOfWorkDesign.md và Phase3Report.md.


## Authentication giai đoạn4

AuthService/TokenService/AccountSecurityService ở Application, validators/DTO/constants/security interfaces độc lập EF/HttpContext. Infrastructure bọc PasswordHasher, JWT, token CSPRNG, Data Protection, SMTP và AuthSecurityStore. CurrentUserService, JWT session validation, cookies/CSRF/authorization/rate limiting ở API.

AuthSecurityStore là abstraction persistence hẹp: transaction-owned SQL user lock, revoke set-based và session projection; không thay toàn Repository/UoW hoặc thêm migration. SMTP không nằm trong transaction. IUnitOfWork giữ nguyên hành vi rollback/cleanup giai đoạn3.

JWT mỗi request được kiểm tra user/family/role từDB. Cookie HttpOnly, access chỉ memory. API có13 action nghiệp vụ + CSRF kỹ thuật; policies fallback secure/Health anonymous. React AuthProvider/routes/client/single-flight tách trách nhiệm.

Options, service và security implementation đăng ký ở đúng layer. AddAuthInfrastructure tách khỏi AddInfrastructure để phần persistence giai đoạn3 không bị ép có JWT/SMTP dependencies trong các test/reuse context cũ. Production domain/application vẫn không referenceEF/Infrastructure.

Xem AuthenticationDesign, AuthorizationDesign, Security, AuthAPI và FrontendAuthDesign. Sự cố test factory và ảnh hưởng dữ liệu được ghi ở Phase4Incident; không coi đây là tình trạng production-ready chưa cần xem xét.

## Giai đoạn6 — Specialty Management

SpecialtiesController public và AdminSpecialtiesController AdminOnly cùng dùng ISpecialtyService/SpecialtyService. Service dùng ISpecialtyRepository mở rộng, IUnitOfWork, IFileStorageService, ISlugGenerator và UserManagementGuard. SlugGenerator stateless singleton, SpecialtyService scoped; repository/context/UoW cùng scope. Không project/package mới, không circular dependency.

SpecialtyRepository thực hiện SQL filters/sort/page và projection correlated counts, không SaveChanges/IQueryable contract. SpecialtyMappings whitelist Name/Description. Hai bộ public/admin DTO không trả entity graph. Không có cột đếm hoặc bảng mới.

File storage mở rộng category/profile trong implementation có sẵn, avatar và specialties có thư mục/public prefix/size riêng; singleton không scoped dependencies. Program composition root giữ pipeline; extension static đăng ký hai scope ảnh. Khóa catalog khi quyết định Name/Slug, khóa Specialty cho update/state/image, transaction do service/UoW quản lý.

Frontend reuse apiClient/MainLayout/AdminLayout/RoleRoute/Modal/ConfirmDialog/Pagination/useDebounce; public không token, admin dùng session hiện có. Các module Doctor/Appointment chưa triển khai; quy ước khóa phối hợp được ghi tại SpecialtyManagementDesign.md.


## Giai đoạn 7 — Doctor/Patient

DoctorService và PatientService phụ thuộc repository interfaces và Unit of Work. ProfileWorkflow chia sẻ provisioning User/Role và thu hồi phiên; không thêm DbContext hoặc cơ chế Auth. Public Doctor dùng projection/DTO riêng; hồ sơ cá nhân dùng identity hiện tại. Xem [thiết kế](DoctorPatientManagementDesign.md) và [báo cáo](Phase7Report.md).


## Schedule Management — giai đoạn 8

ScheduleService/TimeSlotService điều phối use case qua interface repository và UoW có sẵn. TimeSlotGenerator singleton chỉ validate/chia giờ; ScheduleClock dùng TimeProvider và clinic timezone. ScheduleAccess chia sẻ authorization, khóa và transaction; ScheduleMappings chuyển DTO thuần túy. API bind ScheduleOptions, validate khi startup; Infrastructure nhận diện persistence errors và đặt EF OriginalValue, không đưa EF vào Application.

Quy ước mutation: Administration→Doctor→primarySpecialty tăng dần→Schedule→actor/DoctorUser tăng dần, recheck trước ghi. Parent UpdatedAt được force modified để thay RowVersion khi collectionslot đổi. Appointment writer giai đoạn9 phải phối hợp cùng khóa và kiểm tra availability sau khóa; RowVersion không tự chặn insert bảng khác. Chưa kiểm chứng race liênmodule trên SQL. Xem ScheduleManagementDesign.md.


## Appointment — giai đoạn 9

AppointmentService điều phối qua IAppointmentRepository/HistoryRepository và UoW; BookingValidator kiểm tra tài nguyên, TransitionPolicy thuần state machine, CodeGenerator thuần crypto, AppointmentAccess chia sẻ authorization/transaction/locks, Mappings dùng scalar snapshots theo actor. Không thêm project hoặc framework, không EF/HttpContext trong Application.

Thứ tự khóa bổ sung: Administration→Doctor→Patient→primary+selectedSpecialty tăng dần→Schedules tăng dần→Appointment→UserIDs tăng dần. Dùng lại resource Doctor/Patient/Specialty/Schedule/User và global Administration của module trước. RowVersion là original client value; touch schedule khi occupancy đổi. Một transaction cho Appointment và history, kể cả reschedule old+new. Không coi mock là bằng chứng SQL race đã được giải quyết. Xem AppointmentManagementDesign.md.
## Giai đoạn10 — Notification

AppointmentService -> IAppointmentNotificationHandler -> INotificationCreator/ReminderScheduler -> INotificationRepository; tất cả lưu trong UnitOfWork lịch hẹn. Worker -> NotificationDispatcher -> publish transaction -> INotificationRealtimeSender ngoài transaction. Email worker -> EmailNotificationProcessor -> IEmailSender ngoài transaction -> lưu trạng thái. API controller chỉ gọi INotificationService. Domain/EF mapping giữ nguyên.

SignalR adapter và registry ở API vì phụ thuộc Hub/connection auth; workers ở Infrastructure chỉ ScopeFactory, không DbContext singleton. DI composition đăng ký worker tại API qua AddNotificationWorkers. Không event bus/backplane/provider mới. Xem NotificationManagementDesign.md, SignalRDesign.md và BackgroundServicesDesign.md.
## Giai đoạn11 — Review & Rating

ReviewService/ReviewModerationService/ReviewReplyService/RatingService tách trách nhiệm, dùng ReviewAccess điều phối quyền/transaction và ReviewModerationPolicy thuần state. Repository mở rộng typed projection/scope/pagination/aggregate, không IQueryable ra Application. ReviewAccess dùng khóa Administration->Appointment->Users có sẵn, re-read/version trong transaction. Unique AppointmentId vẫn bảo vệ một bản ghi kể cả deleted.

ReviewVersion SHA256 nội dung/timestamps không RowVersion; timestampmonotonic chỉ nhánhReview tại interceptor. Review+notification lưu nguyên tử; handler dùng NotificationCreator/template cũ, worker/Hub cũ sau commit, không mạng trong transaction. Public/Doctor DTO riêng ẩn danh. DoctorDto AVG/COUNT projection và rating sort server trước page, không API/card. Xem ReviewManagementDesign.md và RatingDesign.md.

## Chat — giai đoạn 12

ConversationService/MessageService điều phối qua repository/UoW có sẵn; ChatAuthorizationService kiểm tra tài khoản, role/profile, Appointment ownership và đúng hai member. ChatWrite dùng Administration -> Appointment -> existingConversation -> sortedUsers, revalidate session sau khóa, commit trước realtime. Typed projection/filter/order/page ở SQL, không IQueryable ra Application, không query từng card.

IChatFileStorageService/IChatAttachmentValidator/IChatPresenceService/IChatRealtimeSender là contract trung lập. Infrastructure xử lý private IO, Skia/OpenXML validation, SQL errors và bounded in-memory registry; API xử lý SignalR/stream/multipart. ChatNotice dùng NotificationCreator/template/dedup trong cùng transaction; email NotRequired.

Không sửa Domain/entity/enum/schema/index/migrations. UoW thêm bằng chứng RollbackConfirmed cho compensation; CursorPagedResult nextCursor JSON string để không mất bigint. Frontend lazy shared provider theo user+sid, REST authority, GUID optimistic retry, bounded memory và cleanup. Xem ChatManagementDesign.md, ChatConcurrencyDesign.md và Phase12Report.md; chưa sang Audit Log.


## Audit Log — giai đoạn 13

AuditRequestContext trung lập qua accessor API; Correlation middleware đứng ngoài exception handler. Audit wrapper đứng ngoài authorization để thấy kết quả từ chối trước controller, nhưng actor được đọc lúc event tạo sau authentication.

AuditSaveChangesInterceptor scoped dùng AuditEntryCollector và AuditEventBuffer để tránh vòng phụ thuộc DbContext/repository. Capture allowlist trước Save, resolve identity và FK sau Save; AuditLogWriter Add qua repository, UnitOfWork save audit trong cùng transaction. Save tự mở transaction nếu chưa có; existing transaction không nested/commit hộ. Commit chỉ flush explicit audit còn chờ khi không có business changes chưa lưu.

AuditLogService phục vụ đúng hai GET Admin, server filtering/sort/page, safe DTO. FailureStore context/tracker độc lập sau rollback, không reuse business tracker lỗi. ILogger scope correlation, không file sink/Serilog/worker/outbox mới. Interceptor không sửa Domain/schema; append-only không bảo đảm DBA không chỉnh sửa. Xem AuditInterceptorDesign.md và Phase13Report.md.


## Dashboard & Statistics — giai đoạn 14

DashboardService kiểm tra current role/profile, điều phối IStatisticsRepository hiện có và fill bounded zero buckets/summary. Repository scope theo FK trước aggregate, GROUP BY/COUNT/projection/TOP ở SQL; giữ các phương thức cũ và không IQueryable ra Application. Không UoW/SaveChanges, schema/worker/cache hoặc dependency mới.

Ba endpoint GET tách policy Admin/Doctor/Patient; profile ID lấy từ caller, không client. DashboardPage lazy dùng chung, hook state theo user+sid/role, abort stale request, charts CSS có table alternative. Các SELECT tuần tự không là snapshot transaction; xem DashboardStatisticsDesign.md và Phase14Report.md.
