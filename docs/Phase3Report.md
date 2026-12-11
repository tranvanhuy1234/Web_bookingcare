> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo giai đoạn 3 — Repository Pattern & Unit of Work

## A. Tổng quan

Đã triển khai trực tiếp trong D:\datlichkhambenh: generic read/write, 17 specific repository, Unit of Work, transaction, DI scoped, expression query, tracking, offset/cursor pagination, kiểm thử và tài liệu. Giữ .NET 10/EF Core 10.0.15 và cấu trúc Clean Architecture. Không thêm package, service/controller nghiệp vụ hoặc giao diện.

Baseline trước sửa build 0 lỗi/0 cảnh báo. Workspace không có .git nên git status không thể liệt kê staged/uncommitted; không khởi tạo/reset/commit/push.

Các phần ngoài phạm vi chưa làm: auth/JWT/password/token rotation service, authorization policy, booking/cancel/reschedule workflow, CRUD API, realtime, email/background/audit/dashboard service, frontend nghiệp vụ. Dừng ở giai đoạn 3.

Vấn đề phát hiện và xử lý:
- Test SQL Server phát hiện OrderBy sau projection record không dịch SQL ở User/Doctor/Patient search. Đã chuyển sort/page trước projection và thêm overload QueryPaging; toàn bộ test cuối pass.
- Đã sửa cảnh báo test analyzer; bản build cuối sạch.
- Query đếm mọi bảng ngoài EF trên DB chính ban đầu ra 20 vì có dbo.sysdiagrams. Xác minh lại đúng 19 bảng nghiệp vụ, cùng hai bảng kỹ thuật sysdiagrams và __EFMigrationsHistory. Giữ nguyên sysdiagrams, không sửa schema.
- Không phát hiện lỗi giai đoạn 2 bắt buộc phải sửa Domain/model/configuration.

## B. Cấu trúc mã nguồn

File sửa: Infrastructure/DependencyInjection.cs; README.md; docs/Architecture.md, DevelopmentGuide.md, Roadmap.md.

File mới (ngoài các file build/test result bị ignore):
- backend/BookingCare.Application/Common/Pagination/PaginationParams.cs
- backend/BookingCare.Application/Common/Pagination/PagedResult.cs
- backend/BookingCare.Application/Common/Pagination/CursorPagedResult.cs
- backend/BookingCare.Application/Interfaces/Repositories/Common/IReadRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/Common/IAddRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/Common/IUpdateRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/Common/IWriteRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/Common/IRepository.cs
- backend/BookingCare.Application/Interfaces/Persistence/IUnitOfWork.cs
- backend/BookingCare.Infrastructure/Repositories/Common/ReadRepository.cs
- backend/BookingCare.Infrastructure/Repositories/Common/QueryPaging.cs
- backend/BookingCare.Infrastructure/Repositories/Common/EntityRepository.cs
- backend/BookingCare.Infrastructure/Repositories/Common/Repository.cs
- backend/BookingCare.Application/Models/Queries/RepositoryQueries.cs
- backend/BookingCare.Application/Models/Queries/RepositoryReadModels.cs
- backend/BookingCare.Application/Models/Statistics/AppointmentStatistics.cs
- backend/BookingCare.Application/Interfaces/Repositories/IUserRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IRoleRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IRefreshTokenRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IPasswordResetTokenRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/ISpecialtyRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IDoctorRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IPatientRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IDoctorScheduleRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/ITimeSlotRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IAppointmentRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IAppointmentStatusHistoryRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/INotificationRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IReviewRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IConversationRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IMessageRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IAuditLogRepository.cs
- backend/BookingCare.Application/Interfaces/Repositories/IStatisticsRepository.cs
- backend/BookingCare.Infrastructure/Repositories/Common/AppendRepository.cs
- backend/BookingCare.Infrastructure/Repositories/Common/AppointmentStates.cs
- backend/BookingCare.Infrastructure/Repositories/UserRepository.cs
- backend/BookingCare.Infrastructure/Repositories/RoleRepository.cs
- backend/BookingCare.Infrastructure/Repositories/RefreshTokenRepository.cs
- backend/BookingCare.Infrastructure/Repositories/PasswordResetTokenRepository.cs
- backend/BookingCare.Infrastructure/Repositories/SpecialtyRepository.cs
- backend/BookingCare.Infrastructure/Repositories/DoctorRepository.cs
- backend/BookingCare.Infrastructure/Repositories/PatientRepository.cs
- backend/BookingCare.Infrastructure/Repositories/DoctorScheduleRepository.cs
- backend/BookingCare.Infrastructure/Repositories/TimeSlotRepository.cs
- backend/BookingCare.Infrastructure/Repositories/AppointmentRepository.cs
- backend/BookingCare.Infrastructure/Repositories/AppointmentStatusHistoryRepository.cs
- backend/BookingCare.Infrastructure/Repositories/NotificationRepository.cs
- backend/BookingCare.Infrastructure/Repositories/ReviewRepository.cs
- backend/BookingCare.Infrastructure/Repositories/ConversationRepository.cs
- backend/BookingCare.Infrastructure/Repositories/MessageRepository.cs
- backend/BookingCare.Infrastructure/Repositories/AuditLogRepository.cs
- backend/BookingCare.Infrastructure/Repositories/StatisticsRepository.cs
- backend/BookingCare.Infrastructure/Persistence/UnitOfWork.cs
- backend/BookingCare.Tests/IntegrationTests/Repositories/RepositoryTestBase.cs
- backend/BookingCare.Tests/UnitTests/Pagination/PaginationTests.cs
- backend/BookingCare.Tests/IntegrationTests/Repositories/GenericRepositoryTests.cs
- backend/BookingCare.Tests/IntegrationTests/Repositories/ProfileRepositoryTests.cs
- backend/BookingCare.Tests/IntegrationTests/Repositories/ScheduleAppointmentRepositoryTests.cs
- backend/BookingCare.Tests/IntegrationTests/Repositories/NotificationReviewStatisticsTests.cs
- backend/BookingCare.Tests/IntegrationTests/Repositories/ChatAuditRepositoryTests.cs
- backend/BookingCare.Tests/IntegrationTests/Persistence/UnitOfWorkTests.cs
- backend/BookingCare.Tests/IntegrationTests/DependencyInjection/RepositoryDependencyInjectionTests.cs
- backend/BookingCare.Tests/IntegrationTests/Persistence/UnitOfWorkCleanupTests.cs
- docs/RepositoryDesign.md
- docs/UnitOfWorkDesign.md
- docs/Phase3Report.md.
- docs/Phase3Verification.txt.

Không sửa project reference, csproj, Domain, AppDbContext, configuration, enum, migration, snapshot, database SQL script hoặc frontend source. Không bổ sung NuGet/npm package.

## C. Generic Repository

- IReadRepository<TEntity,TKey>: GetById/GetAll/Find/First/Any/Count/Paged async, Expression, CancellationToken và lựa chọn tracking.
- IAddRepository/IUpdateRepository: khả năng thêm/sửa hẹp. IWriteRepository thêm Remove/RemoveRange; IRepository kết hợp read/write.
- ReadRepository: mặc định AsNoTracking, Id sorting, query tại SQL Server, không IQueryable trong Application contract.
- EntityRepository: thêm/sửa root, detached update phải chọn scalar property, không update graph.
- Repository: generic CRUD vật lý, không đăng ký open generic production.
- AppendRepository: chỉ thêm, dùng cho audit/history, không Update/Remove.

TEntity : BaseEntity<TKey>, TKey : struct/IEquatable<TKey>; hỗ trợ int/long. Composite key dùng UserRole/DoctorSpecialty/ConversationMember và phương thức riêng. Không reflection/dynamic để lấy key.

GetAll chỉ dành danh mục nhỏ; chỉ generic read Role được đăng ký DI. Specific contract cho Notifications/Messages/Audit không public GetAll. Lỗi DB/cancellation không bị chuyển thành false; chưa có quyết định HTTP.

## D. Specific Repository

| Repository | Các phương thức đặc thù |
| --- | --- |
| UserRepository | GetByEmailAsync, GetByNormalizedEmailAsync, GetWithRolesAsync, SearchAsync, EmailExistsAsync, AddRoleAsync, RemoveRole |
| RoleRepository | GetByIdAsync, GetByNameAsync, GetByUserIdAsync |
| RefreshTokenRepository | GetByTokenHashAsync, GetActiveByUserIdAsync, GetByFamilyIdAsync |
| PasswordResetTokenRepository | GetByTokenHashAsync, GetActiveByUserIdAsync |
| SpecialtyRepository | GetBySlugAsync, GetActiveAsync, NameExistsAsync, SlugExistsAsync |
| DoctorRepository | GetByUserIdAsync, GetWithSpecialtiesAsync, GetBySpecialtyIdAsync, SearchAsync, AddSpecialtyAsync |
| PatientRepository | GetByUserIdAsync, GetWithUserAsync, SearchAsync |
| DoctorScheduleRepository | GetByDoctorAndDateAsync, GetByDoctorIdAsync, GetByDateRangeAsync, ScheduleExistsAsync |
| TimeSlotRepository | GetByScheduleIdAsync, GetAvailableSlotsAsync, GetWithScheduleAsync, HasAppointmentsAsync |
| AppointmentRepository | GetByCodeAsync, GetByPatientIdAsync, GetByDoctorIdAsync, GetByTimeSlotIdAsync, IsTimeSlotBookedAsync, HasOverlappingAppointmentAsync, SearchAsync |
| AppointmentStatusHistoryRepository | GetByAppointmentIdAsync |
| NotificationRepository | GetByUserIdAsync, GetUnreadAsync, CountUnreadAsync, GetDueNotificationsAsync, GetPendingEmailsAsync, GetByDeduplicationKeyAsync |
| ReviewRepository | GetByAppointmentIdAsync, GetByDoctorIdAsync, GetPublishedReviewsAsync, GetAverageRatingAsync, CountByDoctorIdAsync |
| ConversationRepository | GetByAppointmentIdAsync, GetByUserIdAsync, IsMemberAsync, GetMembersAsync, AddMemberAsync |
| MessageRepository | GetByConversationIdAsync, GetLatestMessagesAsync, GetMessagesBeforeIdAsync, GetByClientMessageIdAsync, CountUnreadAsync |
| AuditLogRepository | GetByUserIdAsync, GetByEntityAsync, GetByDateRangeAsync, SearchAsync |
| StatisticsRepository | CountPatientsAsync, CountDoctorsAsync, CountAppointmentsAsync, GetAppointmentsByStatusAsync, GetAppointmentsByPeriodAsync, GetAppointmentsBySpecialtyAsync |

Các editable repository có GetByIdAsync/Add/Range/Update/Range, không Remove. Role/Statistics chỉ đọc; AuditLog/AppointmentStatusHistory chỉ đọc/thêm. Chữ ký, bảng quản lý và điều kiện đầy đủ ở [RepositoryDesign.md](RepositoryDesign.md) và các interface Application.

Quyết định quan trọng:
- User list/search và Doctor/Patient projection không chứa password/token hash; GetWithRoles/User lookup entity là hợp đồng nội bộ cho auth tương lai, không phải API response.
- Email lookup nhận NormalizedEmail đã chuẩn hóa; không chuẩn hóa trong repository.
- Name/slug/email existence giữ cả bản ghi soft deleted, hỗ trợ excludeId để khớp unique index.
- Public doctor/specialty/slot query lọc đúng hoạt động và xóa mềm; Appointment/history giữ dữ liệu principal deleted.
- TimeSlot.HasAppointments là mọi lịch sử; booked/available dùng trạng thái 0/1/2/5. Availability không hứa đặt thành công khi có race.
- Overlap xét đúng patient, WorkDate và khoảng nửa mở; loại trừ current appointment khi yêu cầu.
- Notification visible khác due/pending email, job query giới hạn 100, không claim job.
- Review AVG/COUNT chỉ Published và chưa deleted, null average nếu chưa có.
- Message cursor luôn theo ConversationId, bỏ deleted khỏi hiển thị/unread; client dedup theo SenderId/ClientMessageId giữ deleted.
- Statistics SQL GROUP BY theo WorkDate qua schedule/slot, không dùng CreatedAt thay ngày khám, không tính doanh thu.

## E. Unit of Work

IUnitOfWork độc lập 17 repository, không cung cấp context/transaction EF và không Service Locator. UnitOfWork dùng cùng injected AppDbContext.

- SaveChangesAsync: gọi context một lần, truyền token, trả state-entry count.
- BeginTransactionAsync: mặc định ReadCommitted, nhận System.Data.IsolationLevel, không nested/external transaction.
- CommitTransactionAsync: không save ngầm; pending changes ném lỗi và giữ transaction để caller save/rollback hoặc kết thúc scope.
- RollbackTransactionAsync: rollback/dispose bằng cleanup không bị token hủy, clear ChangeTracker, đánh dấu UoW không thể tái sử dụng.
- HasActiveTransaction: phản ánh ownership transaction nội bộ.
- Save/Begin/Commit I/O lỗi: cleanup và ném lại lỗi gốc; cleanup lỗi được đính Exception.Data["UnitOfWork.CleanupFailure"]. Không khẳng định server rollback thành công khi cleanup/kết nối lỗi.
- DisposeAsync giải phóng transaction, không dispose context; idempotent. Sau rollback/lỗi phải kết thúc scope, không attach/save lại entity cũ.

Chi tiết, ví dụ và giới hạn tại [UnitOfWorkDesign.md](UnitOfWorkDesign.md).

## F. Dependency Injection

AddInfrastructure giữ nguyên SQL Server provider, connection và migration assembly:
- AppDbContext: Scoped.
- AuditableEntityInterceptor: Scoped.
- IReadRepository<Role,int> → ReadRepository<Role,int>: Scoped.
- IUserRepository → UserRepository: Scoped.
- IRoleRepository → RoleRepository: Scoped.
- IRefreshTokenRepository → RefreshTokenRepository: Scoped.
- IPasswordResetTokenRepository → PasswordResetTokenRepository: Scoped.
- ISpecialtyRepository → SpecialtyRepository: Scoped.
- IDoctorRepository → DoctorRepository: Scoped.
- IPatientRepository → PatientRepository: Scoped.
- IDoctorScheduleRepository → DoctorScheduleRepository: Scoped.
- ITimeSlotRepository → TimeSlotRepository: Scoped.
- IAppointmentRepository → AppointmentRepository: Scoped.
- IAppointmentStatusHistoryRepository → AppointmentStatusHistoryRepository: Scoped.
- INotificationRepository → NotificationRepository: Scoped.
- IReviewRepository → ReviewRepository: Scoped.
- IConversationRepository → ConversationRepository: Scoped.
- IMessageRepository → MessageRepository: Scoped.
- IAuditLogRepository → AuditLogRepository: Scoped.
- IStatisticsRepository → StatisticsRepository: Scoped.
- IUnitOfWork → UnitOfWork: Scoped.

Không đăng ký open generic CRUD hoặc IWriteRepository<>. Không có generic path để resolve thao tác Remove cho User, Appointment, AuditLog, History. Specific interface là ranh giới sử dụng bình thường, không thay authorization.

Cùng scope cùng context, khác scope khác context; 17 resolve/lifetime test và multi-repository save test đã kiểm chứng. Không new/Dispose context, không BuildServiceProvider hoặc tự tạo scope trong repository/UoW/production DI. Tests có ServiceProvider riêng là test harness.

## G. Pagination

PaginationParams: page 1, size 10, max100; invalid/overflow bị ArgumentOutOfRangeException. TotalPages=0 khi TotalCount=0; Items không null. Sort có Id tie-breaker, whitelist trong DoctorSort/AppointmentSort.

Count/Items là hai query riêng nên có thể thay đổi giữa các lần đọc, không tự tạo snapshot. Count/Skip/Take/Select chạy SQL Server. Cursor Messages: Id giảm dần, beforeId exclusive, size+1, NextCursor null khi hết, không TotalCount/offset.

Tests kiểm tra defaults, invalid/max size, offset overflow, empty/beyond-last page, metadata, stable order, cursor không trùng trang/không lộ phòng khác và soft-deleted messages.

## H. Testing

| Hạng mục | Kết quả cuối |
| --- | --- |
| dotnet restore | Thành công, up-to-date |
| dotnet build --no-restore | 0 warning, 0 error |
| dotnet test --no-build --no-restore | 168 Passed, 0 Failed, 0 Skipped |
| SQL Server tests | 136 thực thi trên SQL Server thật |
| Test không cần SQL | 32 (pagination, DI/contract, model) |
| Pending model changes | Không có |
| Health /api/health | HTTP 200, Healthy / BookingCare API is running |
| Swagger HTML | HTTP 200 |
| Frontend build/lint | Thành công |

Có 96 test case bổ sung so với 72 case giai đoạn 2. Test cuối dùng BookingCareDB_Tests_6eaf38ded04b4d0b9c655c60ff91bdc0 mới; không ghi dữ liệu kiểm thử vào BookingCareDB chính. Các database test được giữ lại, không drop/reset.

Kiểm chứng gồm generic int/long/expression/track/no-track/cancellation/stage-only; 17 specific và SQL translation; safe projection, visibility, schedule/slot/overlap/history; notification/review/statistics aggregates; message cursor/unread/membership; audit append-only; UoW save nhiều repo, pending commit, independent-context commit/rollback, cleanup/dispose, cancellation, isolation, nested rejection, unique/concurrency failure. Fault injection kiểm tra cleanup không che lỗi gốc hoặc giả thành công.

Bằng chứng: backend/TestResults/Phase3.trx (Git ignore), [Phase3Verification.txt](Phase3Verification.txt). Không có test cuối bị skip. Chưa kiểm thử nghiệp vụ/service không tồn tại, mọi tổ hợp dữ liệu, performance ở quy mô production hoặc mất kết nối thực tế trong thời điểm commit; cleanup failure được kiểm thử bằng interceptor trên provider SQL Server. Không dùng InMemory/SQLite để tuyên bố kiểm chứng constraint/transaction.

## I. Database

- 19 entity và 19 bảng nghiệp vụ giữ nguyên; 8 migration cũ.
- Hash so sánh 18 file (8 migration + 8 Designer + snapshot + SQL script): **0 file thay đổi**.
- Không tạo/xóa migration, không pending model changes, không đổi column/key/index/enum/query filter.
- Không chạy database update/drop/reset lên database chính trong giai đoạn 3.
- Database chính có thêm dbo.sysdiagrams ngoài EF model, bảng kỹ thuật hỗ trợ diagram; không phải bảng nghiệp vụ thứ 20 và không do migration giai đoạn 3. Không xóa/sửa bảng này.
- Không có vấn đề schema bắt buộc người dùng duyệt thay đổi; các chính sách business/concurrency tương lai vẫn ở BusinessRules.md.

## J. SOLID và Design Pattern từ code thực tế

- SRP: QueryPaging chỉ xử lý pagination/validation truy vấn; repository truy cập dữ liệu; UnitOfWork lưu và quản lý transaction.
- OCP: thêm specific repo không phải thêm property vào IUnitOfWork; QueryPaging có thể tái sử dụng cho projection mới.
- LSP: AuditLogRepository kế thừa AppendRepository, không thừa kế CRUD rồi ném NotSupported khi Update/Remove.
- ISP: IAddRepository/IUpdateRepository/IReadRepository tách khả năng; audit/history không public write/delete không phù hợp.
- DIP: IUserRepository/IUnitOfWork ở Application chỉ dùng Domain/BCL; EF implementation ở Infrastructure, API composition root chọn SQL Server.
- Repository Pattern: DoctorRepository gom projection/filter/sort chuyên biệt, không để service tương lai lặp LINQ EF.
- Unit of Work: một SaveChangesAsync ghi pending từ UserRepository và SpecialtyRepository dùng chung scope.
- DI: 17 specific và UoW AddScoped; provider/constructor bảo đảm cùng context, không repository tự new context.

## K. Quyết định kỹ thuật bổ sung

1. Không generic CRUD production vì entity hiện tại đều có ràng buộc xóa/lịch sử; giữ implementation cho trường hợp hợp lệ, kiểm tra bằng synthetic Role trong SQL test. Ưu điểm giữ hợp đồng bảo vệ; nhược điểm khi thêm entity CRUD phải đăng ký có chủ đích.
2. Generic read chỉ đóng cho Role; tập lớn đi qua specific capped/paged contract.
3. Thêm hai capability interface Add/Update, EntityRepository/AppendRepository và QueryPaging helper để tránh lặp và giữ ISP; không thêm framework.
4. Detached Update yêu cầu scalar expressions; an toàn hơn graph update nhưng caller phải nêu field được sửa, bảo toàn rowversion và không reuse object sau rollback.
5. Pagination invalid bị từ chối, không clamp; cursor newest-first, bỏ deleted và giữ deleted khi dedup. Size max100.
6. utcNow bắt buộc Kind.Utc; range DateOnly inclusive, Audit datetime range [from,to). Không tự đổi múi giờ.
7. Token active queries bounded; family/history/audit paged; due notifications chưa published, pending emails đã published/đến lịch và dưới maxRetries. Đây chưa phải job reservation.
8. Doctor IsActive search/read model là doctor active AND user active; filter false lấy trường hợp ít nhất một inactive.
9. Rollback/lỗi I/O vô hiệu UoW scope, clear tracker; validation pending commit cho phép sửa bằng Save trước commit. Cleanup lỗi giữ thông tin mà không che lỗi gốc.
10. Không bật retry strategy; không coi transaction/availability query thay thế constraint hoặc giải quyết hết race.
11. Statistics không lưu table mới, không revenue; nhóm theo WorkDate thật. Không scope authorization trong repository.
12. Giữ sysdiagrams đã phát hiện, phân biệt hai bảng kỹ thuật khi đếm 19 business tables.
13. Không thêm package, schema hoặc tính năng giai đoạn 4; không commit/push.

## Cây thư mục thực tế

Bỏ qua bin, obj, TestResults, node_modules, dist và .env local.
```text
.config/
  dotnet-tools.json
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
      Pagination/
        CursorPagedResult.cs
        PagedResult.cs
        PaginationParams.cs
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
      Persistence/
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
      Services/
        .gitkeep
    Mappings/
      .gitkeep
    Models/
      Queries/
        RepositoryQueries.cs
        RepositoryReadModels.cs
      Statistics/
        AppointmentStatistics.cs
    Services/
      .gitkeep
    Validators/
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
    Persistence/
      .gitkeep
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
    BookingCare.Infrastructure.csproj
    DependencyInjection.cs
  BookingCare.Tests/
    IntegrationTests/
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
      Services/
        .gitkeep
      Validators/
        .gitkeep
    BookingCare.Tests.csproj
  BookingCare.sln
database/
  BookingCareDB.sql
  README.md
docs/
  Architecture.md
  BusinessRules.md
  DatabaseDesign.md
  DevelopmentGuide.md
  ERD.md
  Phase1Report.md
  Phase2Report.md
  Phase2Verification.txt
  Phase3Report.md
  Phase3Verification.txt
  RepositoryDesign.md
  Roadmap.md
  UnitOfWorkDesign.md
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
README.m/
.gitignore
README.md
```
