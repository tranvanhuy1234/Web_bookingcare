# Audit interceptor và transaction

## Capture và giá trị gốc

AuditableEntityInterceptor timestamp chạy trước AuditSaveChangesInterceptor. Collector gọi DetectChanges, duyệt snapshot danh sách entries; chỉ scalar allowlisted hoặc tên trường nhạy cảm đã đổi. Không serialize graph/Navigation/ChangeTracker. UpdatedAt/CreatedAt tự động, token và Message không tạo audit.

Added: OldValues=null, NewValues fields được phép. Modified: chỉ field thực sự changed; Deleted: OldValues tối thiểu, NewValues=null. IsDeleted false->true là SoftDeleted, true->false là Restored; IsActive đổi là Activated/Deactivated. Enum serialize tên ổn định. AppointmentStatusHistories vẫn phục vụ lịch sử chuyên biệt, không thay bằng AuditLogs.

Tên trường cá nhân/Review có thể xuất hiện trong ChangedFields nhưng giá trị không vào bộ nhớ audit. Tên trường chỉ được giữ nếu thuộc marker policy của entity.

Repository generic đánh dấu detached Update vào AppDbContext.AuditUnknownOriginals. Với đường đó OldValues=null, NewValues có OriginalUnavailable=true; không bịa old values hoặc suy action state-change từ original không tin được. Hai luồng User update thông tin đã chuyển sang tracked query trước Apply để giữ original chính xác. Các writer khác dùng tracked query hiện có.

OriginalValues của entity được query là snapshot lúc query, không tự chứng minh đúng trạng thái SQL ngay tại UPDATE. Các use case quản trị có khóa/version giữ cơ chế cũ; những cập nhật không khóa có thể stale. Custom Attach ngoài repository hoặc SQL trực tiếp có thể vượt capture; phải dùng protocol hoặc ghi explicit event với dữ liệu đáng tin.

## Identity do SQL sinh

Capture giữ Pending(EntityEntry, fields cũ/mới, tên field có giá trị temporary) ở bộ nhớ scoped. Sau save:
1. Đọc key thực từ entry; không temporary/null/0/âm.
2. Composite key định dạng ổn định theo metadata, ví dụ UserId:10|RoleId:2.
3. Refresh cả FK temporary trong NewValues sau SQL fixup, tránh lưu UserId âm khi tạo User+Patient/Doctor/UserRole cùng save.
4. Stage event vào buffer; writer sanitize và tạo AuditLog.
5. Save audit trong transaction đang mở.

Không insert AuditLog ở SavedChanges bằng lời gọi SaveChanges đệ quy. SavedChanges chỉ hoàn thiện event. Audit entity được loại khỏi collector, vòng save thứ hai không tạo audit của audit.

## UnitOfWork

SaveChangesAsync khi audit Enabled và chưa có explicit transaction sẽ mở transaction do chính nó sở hữu. Nếu đã có, tham gia mà không nested/commit hộ service.

Luồng:
BEGIN -> Save business -> CompleteSave resolves IDs -> Flush/Add audit -> Save audit -> COMMIT nếu UoW Save tự mở transaction.

Nếu service sở hữu transaction, Save không commit; service commit sau các bước nghiệp vụ còn lại. Nhiều Save có thể tạo các log thay đổi khác nhau trong cùng transaction, không gộp theo CorrelationId. Save tiếp theo không có thay đổi được phép sẽ không ghi trùng timestamp.

CommitTransactionAsync vẫn từ chối business changes chưa Save. Riêng event explicit còn chờ (ví dụ Logout dùng ExecuteUpdate đã ghi rồi) được flush và save audit trước commit, với điều kiện tracker không có pending business changes. Không biến Commit thành Save ngầm nghiệp vụ.

Save business hoặc audit lỗi: Abort rollback, discard collector/buffer/descriptions/recorded flags, clear tracker/unknown-original set, scope không tái sử dụng. Nếu commit đã attempt mà mất phản hồi, kết quả bền vững có thể chưa xác định; không báo rollback thực chắc chắn. RollbackConfirmed của giai đoạn12 vẫn chỉ true nếu chưa commit attempt và rollback/cleanup thành công, giữ nguyên chính sách file compensation Chat.

Direct AppDbContext.SaveChanges với entity cần audit nhưng không transaction bị interceptor từ chối; production writer phải dùng UoW. AuditFailureStore cố ý tạo context độc lập chỉ timestamp interceptor để tránh recursion, nhưng vẫn Add qua repository và Save/Commit qua UoW.

## Failure event

AuditContextMiddleware bao ngoài exception handling và authorization, sau downstream đọc status thực. Nếu có business transaction còn mở thì rollback trước. Writer discard; AuditFailureStore tạo tracker/context khác, chỉ AuditLog, không thể save entity nghiệp vụ thất bại của tracker cũ. Timeout3giây. Nếu rollback cleanup không xác nhận được, không tiếp tục ghi failure bằng tracker lỗi; ghi technical failure và giữ kết quả gốc.

Nếu failure-store không lưu được, log loại lỗi/correlation, không đổi401 thành200 hoặc che lỗi auth, không vòng lặp audit-error. Không retry tự động/database outbox. Một số failure trước controller (CSRF/modelbinding/rate limit) không thuộc lựa chọn sự kiện hoặc không có meaningful business outcome.

## Direct SQL hiện có

| Đường ghi | Cách xử lý audit |
|---|---|
| AuthSecurityStore revoke token/reset token bằng ExecuteUpdate | Không snapshot token; Login/Refresh/Logout/LogoutAll/Revoke/Password service ghi explicit semantic event; thay đổi User/Role đi collector trong TX |
| NotificationRepository.MarkReadAsync ExecuteUpdate | Chủ đích không audit read/read-all |
| ExecuteSqlRaw/Interpolated sp_getapplock | Chỉ khóa, không dữ liệu nghiệp vụ cần snapshot |
| Repository tracked Add/Update/Remove | Collector capture |
| SQL ngoài ứng dụng, bulk/raw SQL mới, custom Attach | Không tự được bao phủ; phải bổ sung explicit event/protocol trước khi sử dụng |

Không có migration/trigger/outbox mới. Bảo đảm source protocol khác với bằng chứng SQL transaction thực.

## Kiểm chứng

AuditTransactionTests dùng DbConnection/DbTransaction giả và suppressed SaveChanges trong bộ nhớ, không SQLite/SQL Server. Kiểm tra implicit/explicit ownership, audit failure rollback orchestration, explicit event trước commit và từ chối pending business changes. Metadata tests ToQueryString/ChangeTracker không mở kết nối. Chưa kiểm chứng SQL commit/rollback, locks, generated identity/FK và duplicate/race thực; không ghi database chính để đạt test.
