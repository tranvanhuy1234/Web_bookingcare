# Bảo mật Audit Log

## Field allowlist

| Entity | Giá trị được lưu |
|---|---|
| User | IsActive, IsDeleted, LockoutEnd |
| UserRole | UserId, RoleId |
| Doctor | UserId, IsActive, IsDeleted, ExperienceYears, ConsultationFee |
| Patient | UserId, IsActive |
| Specialty | Name, Slug, IsActive, IsDeleted |
| DoctorSpecialty | DoctorId, SpecialtyId, IsPrimary, IsActive |
| DoctorSchedule | DoctorId, WorkDate, IsActive; SlotCount tổng hợp |
| TimeSlot | DoctorScheduleId, StartTime, EndTime, IsBlocked |
| Appointment | Status, TimeSlotId, ConsultationFee, RescheduledFromId |
| Review | AppointmentId, Rating, ModerationStatus, IsDeleted |
| Notification | Type, AppointmentId khi tạo thông báo nghiệp vụ được chọn |
| Conversation | AppointmentId, Type, IsActive |

FullName/email/phone/avatar, profile cá nhân, Biography/ClinicAddress, Note/BlockReason, Review Comment/DoctorReply/ModerationReason chỉ ghi tên trường đã đổi nếu đã chọn theo dõi, không giá trị. Một số property marker không tồn tại ở entity tương ứng sẽ bị bỏ qua theo EF metadata; thay đổi User được ghi ở User.

Không Message/attachment/privatepath/binary/draft/reply preview, RefreshToken/PasswordResetToken snapshot, password/hash/JWT/cookie/headerauthorization, healthreason/diagnosis. Entity/property mới mặc định không audit; không serialize rồi mới che.

## JSON và dữ liệu lịch sử

JSON object nông, maxdepth4, type-check scalar theo property/domain enum, snapshot<=16384UTF8bytes mặc định. Quá giới hạn hoặc JSON lỗi trả object {_omitted:true}, không cắt chuỗi JSON. ChangedFields chỉ chứa marker names được phép. Invalid types/nested object không đi qua scalar allowlist.

Ghi và đọc đều sanitize. Historical Action lạ trở thành Historical.Unknown, EntityName ngoài policy bị ẩn, EntityId chỉ numeric-long hoặc composite-key grammar, CorrelationId chỉ32hex. Detail repository dùng CASE/LEN để bỏ snapshot>16384characters ngay SQL trước tải; sanitizer vẫn kiểm tra byte limit. Không sửa record lịch sử để làm sạch. List không select OldValues/NewValues/UserAgent/IP.

Tên actor hiện tại là dữ liệu hiển thị cần thiết, React render text; không trả User graph/email/hash. Không cho audit trở thành đường Admin đọc Chat hoặc review text.

## Context và Correlation

Server lấy Activity.TraceId nếu có, nếu không tạo GUIDN. Bỏ qua X-Correlation-ID từ client. Correlation có trước exception handler, lưu Items, logging scope và response header; cùng request có nhiều audit hợp lệ. Không dedup bằng correlation, không dùng nó như token/quyền truy cập.

Actor từ validated principal sau authentication, service auth thành công có thể cung cấp actor đã xác minh từ DB. IP từ Connection.RemoteIpAddress; không đọc X-Forwarded-For trực tiếp hoặc tự tin mọi proxy. Chưa thêm forwarded-header trust; deployment proxy cần cấu hình KnownProxies/Networks riêng.

UserAgent là input tùy ý nên chỉ giữ known product/version (Mozilla/Chrome/Firefox/Safari/Edg/curl/PostmanRuntime...), bỏ nội dung khác, unknown hiện marker. Không fingerprint/GeoIP. Path bỏ query/fragment, route/literalsegments trong allowlist, segment khác thay {value}; không full URL/token/slugs từ client. HttpMethod allowlist, field lengths theo schema. HTTP StatusCode null khi chưa biết trong transaction; không thêm giả200 hay update log sau response.

## Failure và flood

Sự kiện chọn: LoginFailed/RefreshFailed; Admin401/403; privateChat/Appointment403/404 với authenticated principal; business mutation409 ở quản trị/lịch hẹn. TokenReplay dùng explicit event trong transaction thu hồi token, middleware không thêm RefreshFailed trùng.

SecurityGate tối đa10failure/action+IP/phút,200failure tổng/phút,2048keys; technical log số suppression theo lũy thừa2 và lúc rollover để không spam từng dòng. Không log IP/key raw trong diagnostic. Rate limiting hiện có vẫn giữ. Guard không áp dụng success business event. Sự kiện vượt giới hạn bị mất có báo technical count, không hứa ghi mọi request hoặc IDS.

Failure ghi context độc lập sau rollback với timeout3s; lỗi ghi audit không thay đổi kết quả auth. Không stacktrace/exception message vào AuditLogs.

## Append-only và giới hạn

IAuditLogRepository append/read, hai API GET, UI không edit/delete/export, interceptor từ chối Modified/Deleted. Không có DB permission/tamper-evident chain/immutable storage; DBA vẫn sửa được. Không compliance hoặc chứng nhận dữ liệu y tế.

Không audit mọi GET/health/swagger/CORS/static/SignalR heartbeat/typing/presence/read receipt, mọi message hay notification dispatch/read/retry. Không gửi notification/email khi audit, không AuditHub hoặc worker mới.

Options mặc định bật. Tắt Audit hoặc category là cấu hình server rõ ràng; không API settings. Tắt toàn bộ có startup warning, ghi rõ ở host smoke. Không tự retention/delete audit; dung lượng sẽ tăng, cần quyết định quản trị và đánh giá bảo mật trước triển khai thực tế.
