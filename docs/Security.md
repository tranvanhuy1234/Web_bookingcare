# Security — trạng thái hiện hành

## Cấu hình bắt buộc

JWT secret không có mặc định; startup từ chối key ngắn/thiếu issuer/audience hoặc lifetime ngoài giới hạn. Sinh64 byte CSPRNG và lưu User Secrets/environment, không source/README/log. Options validation lúc startup cho Authentication, Frontend và limiter; SMTP được kiểm tra an toàn khi gửi Password Recovery, không chặn khởi động. Không bật sensitive EF logging; EF category bị tắt trong cấu hình API để lỗi duplicate hash không vô tình đi vào log.

PasswordHasher ASP.NET Core quản lý salt/PBKDF2, iteration210000; password15–128, Unicode/space giữ nguyên. Denylist local có giới hạn, chưa thay danh sách compromised-password production.

Access15 phút, refresh7 ngày, family30 ngày, reset15 phút. Hash random token bằng SHA-256; không dùng SHA-256 đơn thuần cho password. Giữ token root/rotation history để tính tuổi phiên và replay.

## Cookie/CSRF/CORS/HTTPS

Refresh HttpOnly, host-only, path /api/auth, Strict. Dev HTTP không Secure là ngoại lệ local; HTTPS và production Secure. Production HTTPS redirect/HSTS; frontend/allowed origins phải HTTPS. Dev ưu tiên proxy. Mô hình cross-site cần thiết kế SameSite=None/Secure riêng, hiện không được giả định hỗ trợ.

Antiforgery cookie/token của ASP.NET Core cộng Origin check cho tất cả auth mutation, không chỉ CORS/SameSite. CSRF token không phải refresh token. Token cấp qua endpoint kỹ thuật GET /auth/csrf. Không public token thật qua logs.

CORS origin cụ thể, credentials, không AllowAnyOrigin. Forwarded headers chưa được tin cậy tự động; không dùng X-Forwarded-For tùy ý làm danh tính/IP. Trước deploy reverse proxy cần cấu hình known proxies và giới hạn header phù hợp. Limiter hiện in-memory theo IP/action và hash normalized email, không distributed; sau proxy chưa cấu hình IP thật có thể bị gom IP, cần xem lại trước production.

## Data Protection

Data Protection giữ cho antiforgery/cookie; đã bỏ provider/purpose riêng của Email verification. Key ring mặc định ở user profile/BookingCare/Keys, ngoài Git, Windows DPAPI bảo vệ at-rest. Service identity phải giữ profile/key ring ổn định qua restart, quyền thư mục hẹp và backup được bảo vệ. Có thể cấu hình DataProtection:KeyPath. Production non-Windows hiện fail closed cho đến khi bổ sung encrypted key storage phù hợp; không âm thầm dùng plaintext keys.

Tài liệu Microsoft: [Data Protection configuration](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0), [time-limited payloads](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/consumer-apis/limited-lifetime-payloads?view=aspnetcore-10.0), [antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).

## Concurrency và thu hồi

SQL transaction-owned sp_getapplock Exclusive theo User, timeout10 giây; mọi auth mutation quan trọng dùng chung khóa. Không thêm schema. Strict replay revoke family có thể logout khi client gửi trùng/mất response; không tự retry network request không rõ kết quả. Frontend single-flight/Web Locks giảm vấn đề nhưng fallback browser thiếu APIs vẫn có thể phải login lại.

JWT được kiểm tra phiên/user/roles trong DB mỗi request, không fail open khi DB lỗi. Request đã được xác thực trước revocation có thể còn đang chạy. Future role-management/critical business actions cần dùng khóa/transaction đúng ranh giới. Không tuyên bố đã giải quyết mọi race của hệ thống y tế.

## Logs, email link và secret

Không log password/hash, token/hash, Authorization/Cookie, SMTP secret hoặc connection string. Replay chỉ log event code chung; exception middleware log type/traceId, không raw exception/payload/SQL. Email links chứa token có thời hạn cần cho flow, không đưa token vào error; frontend remove query, referrer=no-referrer, không third-party analytics/assets. Production access/proxy logs cũng phải loại query của token routes.

SMTP sau commit, timeout10 giây, TLS mặc định; plaintext chỉ loopback Development. Register/Login không gọi SMTP; Password Recovery trả response trung tính khi không gửi được, giữ log kỹ thuật an toàn. Collector local chỉ dùng test, không relay Internet. FakeEmailSender trong integration test không chứng minh gửi email thật; E2E đã kiểm tra SMTP tới collector local, chưa kiểm tra hộp thư Internet.

Bootstrap Admin chủ động, secret input, không account mặc định, không nâng quyền account có sẵn; xóa bootstrap config sau dùng.

## Sự cố đã được xử lý theo phê duyệt

Lần test host đầu capture nhầm connection string và đã thêm9 tài khoản giả vào BookingCareDB. Đã sửa factory override DbContext tường minh, guard resolved database và thêm cờ --require-test-database cho E2E. Sau khi người dùng cho phép ngày09/12/2026, đã vô hiệu hóa đúng9 tài khoản giả và thu hồi4 refresh token; giữ nguyên bản ghi. Xác minh không còn token chưa thu hồi của nhóm này. Xem Phase4Incident.md và Phase4RemediationVerification.txt; đây không thay thế đánh giá bảo mật production.

## Giới hạn

Chưa MFA/External IdP, distributed rate limiting, real Internet SMTP verification, penetration/load test, protected key storage non-Windows production hoặc chứng nhận tuân thủ y tế. Không mô tả đồ án self-issued JWT là production-ready cho toàn bộ dữ liệu sức khỏe.

## Bổ sung giai đoạn 5

Resource ownership: users/me và avatar lấy danh tính ICurrentUserService, không nhận userId của client. Quản trị có AdminOnly tại controller và kiểm tra DB actor ở service. Actor được kiểm tra lại sau khóa, hạn chế TOCTOU khi hai Admin thay quyền lẫn nhau.

Mass assignment: Request chỉ có tên/phone, mapping whitelist và scalar update tường minh; không serialize User entity/password/token. Các trường trạng thái/Role/Email không đi qua form sửa tài khoản.

Admin protection: khóa SQL chung cho mọi state/role mutation, rồi khóa actor/target tăng dần, đếm Admin active/chưa xóa/chưa lockout. Count/decision/write/revocation cùng transaction. Không hứa bảo vệ trước lockout từ Auth hoặc can thiệp SQL bên ngoài; test cross-deactivate/cross-role-removal dùng request/DI scope độc lập.

Sessions: revoke cùng transaction, phối hợp khóa account với refresh rotation; SessionValidator từ chối JWT thuộc family đã revoke và dùng roles hiện tại từ DB. Không có SignalR, thay đổi thiết bị khác thấy ở request tiếp theo.

File Upload: đếm byte thực <=5 MiB, kiểm tra extension và codec, pixel cap trước decode, re-encode PNG bỏ metadata, GUID CreateNew, đường dẫn có ranh giới, không nhận URL xóa từ client. Public static scope chỉ avatar, nosniff, không directory listing. Preview được revoke và file không vào LocalStorage. Xem FileStorageDesign.md cho orphan/commit outcome unknown, ảnh public/cache, native assets và giới hạn orientation.

Không bổ sung audit module, cloud storage hoặc schema. Tiếp tục giữ log không có token, password, bytes ảnh hay toàn bộ thông tin cá nhân.

## Email chưa được chứng minh quyền sở hữu

Không yêu cầu Email verification cho login/refresh/session/role/Admin eligibility. Giữ cột IsEmailVerified và giá trị cũ; tài khoản mới false, không gán true giả tạo hoặc claim email_verified=true khi xác thực phiên. Bất kỳ người đăng ký nào cũng có thể nhập Email họ chưa chứng minh sở hữu, có nguy cơ nhập sai hoặc mạo danh địa chỉ. Không coi Email là danh tính thật đã xác thực. Password Recovery chỉ dùng token entropy cao gửi đến đúng Email đăng ký và token dùng một lần, không cho đặt mật khẩu khi thiếu token.

Đã gỡ hai API và provider/validator/template/config verification, nhưng giữ Data Protection, CSRF/CORS/HttpOnly, hashing, limiter/lockout, rotation/replay/revoke và ownership. Không đổi thời hạn token hoặc password policy. Có thể bổ sung verification trở lại tương lai bằng quyết định nghiệp vụ riêng, không sửa giá trị DB hàng loạt.

## Giai đoạn6 — Specialty Management

Hai public endpoint AllowAnonymous có chủ đích, chỉ active/chưa xóa, không internal DTO. Mười admin endpoint AdminOnly và service recheck DB actor; không khôi phục verified gate. Input chỉ Name/Description, server cấp Slug, separate image/state endpoints, không client Role/path/DoctorCount hoặc ImageUrl assignment.

Upload specialty dùng engine ảnh hiện có với category server chọn, 5 MiB/1200×800/20 triệu input pixels, PNG re-encode bỏ metadata, GUID tên file, nosniff/public prefix riêng. Public image URL không dùng cho hồ sơ y tế/chat/private. Không thể thu hồi bản đã cache hoặc đã tải.

SQL catalog/specialty locks, exact unique index classification và UoW rollback giúp không mất dữ liệu/trạng thái trong writers giai đoạn6. Không retry trên context invalid sau Save failure. Image/SQL không có distributed atomicity; uncertain commit cần reconciliation. Không thêm audit module/cloud/Redis. Giới hạn writer tương lai và ảnh public tại SpecialtyManagementDesign/FileStorageDesign.


## Doctor/Patient — giai đoạn 7

API Admin dùng policy AdminOnly; self-service kiểm tra role và UserId từ identity. Public Doctor không lộ email/phone/dữ liệu Patient hoặc xác thực. DTO cập nhật giới hạn trường, không cho sửa role, UserId hay trạng thái ngoài endpoint chuyên biệt. Provisioning và thêm role/thu hồi phiên là transaction nguyên tử; không yêu cầu xác minh email. Xem [API và lỗi](DoctorPatientManagementAPI.md).


## Schedule — giai đoạn 8

DoctorSchedulesController dùng DoctorOnly và ownership resolve từ UserId hiện tại; không nhận DoctorId để phân quyền. AdminSchedulesController dùng AdminOnly, service kiểm tra lại role/trạng thái dưới khóa. Hai public actions availability được AllowAnonymous có chủ đích; public DTO không chứa note/reason/version/Patient/Appointment. Không yêu cầu emailverification mới.

DTO whitelist, Base64RowVersion8byte và EF OriginalValue ngăn ghi đè từ client lỗi thời; không retry ghi sau409/lỗi mạng. Không log note/reason/password/token/connection string. Không API tạo Appointment hoặc dữ liệu seed mới. Xem ScheduleManagementAPI.md.


## Appointment — giai đoạn 9

Ba controller có policy theo endpoint và NoStore. Ownership resolve từ current User, không tin PatientId/DoctorId do client gửi. User nhiều role không union quyền giữa endpoint. Patient chỉ lịch mình, Doctor chỉ lịch thuộc Doctor profile, Admin vẫn theo state machine. Code không là credential. Doctor/Admin chỉ nhận Patient fields tối thiểu; Patient response không có patient object, không public Appointment API.

Booking/transition/reschedule kiểm tra lại dưới khóa và client RowVersion OriginalValue. Không log reason/health note/hash/token/connection secrets. Plain JSX, không reason/Patient dữ liệu riêng trong URL/storage. Mọi frontend write tắt auth replay, không tự retry khi chưa rõ commit; read giữ refresh hiện có. Login/Register/PublicRoute chỉ nhận booking return URL nội bộ qua whitelist, không auto-create/grant role. Xem AppointmentManagementAPI.md.
## Bảo mật Notification/SignalR

5 REST Authorize/session-validated/current-user-only/NoStore. DTO không email/key/retry/recipient, bigintID string. Hub exact path query JWT, origin allow-list, redaction URL trước middleware ứng dụng và hạn chế hosting request logs; reverse proxy phải tự redaction access_token. Clients không chọn recipient/group. Sender revalidate session+expiry cho từng connection đúng User, payload chỉ ID; REST authorize lại. Không bảo đảm revoke đóng ngay idle connection.

Frontend token factory dùng authRuntime/refresh hiện có; logout/chuyển sid dừng connection/handlers/requests/retry/cache/toast; nội dung React text, route allow-list theo reference/role. authReturnUrl chỉ bổ sung /notifications chính xác và giữ booking allow-list.

Email mặc định off, require allow-list recipient được phép; không bật email verification bắt buộc, không dựa vào email chưa xác minh để gửi tự động. SMTP TLS ngoài Development loopback, secrets ngoài repo, generic mail không PHI. Không log token/address/content/symptom, chỉ FailureType. Xem SignalRDesign.md và EmailNotificationDesign.md.
## Quyền riêng tư và concurrency Review

Review private endpoints require role/session/current-user ownership tại service và repository scope. Admin bị chặn conflictinterest tác giả/DoctorUser kể cả nhiều role, không giả danh sửa/reply/xóa. PublicReviewDto/DoctorReviewDto ẩn danh ở backend, không PatientId/UserId/Email/Phone/DOB/AppointmentReason; Public không AppointmentId/Code/decision/version. Historical profile không bị globalnavfilter vô tình làm mất quyền hợp lệ; write vẫn kiểm tra actor/profile hoạt động.

ExpectedVersion không auth: SHA256 đủ state, so dưới SQL transaction/app lock, DELETE qua X-Expected-Version; stale409 không tự override. TimestampReview tăng khi clock bằng/lùi, không tương đươngRowVersion; out-of-band writer vẫn là giới hạn. Không schema/migration mới.

Comment/reply plainReacttext, không HTMLexecution, có warningPHI. Notification generic/noemail/noComment/Reason payload, route theo reference/role + int-string whitelist. Không log nhạy cảm hoặc auditmodule mới. Private state vẫn qua Auth/Notification provider cleanup. Xem ReviewManagementDesign.md và Phase11Report.md.

## Private Chat — giai đoạn 12

Mọi REST/Hub/delivery/download xác minh session, account/role/profile hiện tại, Appointment owner và membership; Admin đơn lẻ không đọc nội dung. Group không thay authorization. Events chỉ ID tối thiểu; generic notification không text/name/file/PHI, email NotRequired. JWT query chỉ exact Hub transport routes, Origin allowlist/redaction như NotificationHub; REST/ảnh không query token. Proxy phía trước vẫn phải tránh log queryJWT.

File ngoài public roots, tên random, no-overwrite, kiểm tra traversal/reparse, API stream có quyền/no-store/nosniff/attachment. Ảnh decode+PNG reencode; Office/XML/ZIP hạn chế; PDF bị từ chối vì không có parser tin cậy. Không antivirus/encryption-at-rest/quota/retention tự động. Filesystem TOCTOU cần ACL; chưa chứng minh bảo mật upload/filesystem thực. Unknown commit giữ file, không tự dọn; tombstone không thu hồi bản tải xuống.

Frontend plaintext, BigInt stringIDs, no persistent private cache, abort/clear/stop/revoke khi đổi conversation/session/logout, một previewblob. Presence registry bounded một instance; revoke idle không tức thời, revalidate trước methods/delivery/presence/expiry. Hash version dưới khóa không tương đương RowVersion. Xem ChatFileStorageDesign.md/ChatSignalRDesign.md/ChatConcurrencyDesign.md. Không chứng nhận phù hợp dữ liệu y tế production.


## Audit Log — giai đoạn 13

AdminOnly policy, JWT/session và current account/role guard trước đọc; chỉ hai GET no-store. Field allowlist trên cả ghi/đọc, JSON bounded/depth/type-check; lịch sử không tin cậy không trả nguyên văn. EntityId bigint string, actor name hiện tại; không lộ User graph hoặc Chat/reviewtext.

Server correlation TraceId/GUIDN, bỏ X-Correlation-ID từ client; IP từ Connection, không tin X-Forwarded-For tùy ý. UserAgent chỉ known product/version, không raw chuỗi tùy ý; path bỏ query/fragment và thay segment không được phép. Failure gate bounded có technical suppression count, không IDS.

Success audit trong UoW transaction, failure dùng context mới sau rollback. Interceptor chống update/delete ở đường EF, không tamper-proof DBA/rawSQL. Không file log, sink/monitoring/worker/outbox hoặc retention tự động. Audit mặc định bật; smoke API riêng Audit__Enabled=false để tránh ghi mainDB. Chưa kiểm chứng SQL writes/transaction hoặc fullstack thực. Xem AuditSecurityDesign.md và Phase13Verification.txt.


## Dashboard — giai đoạn 14

Ba GET có role policy và current account/profile guard. Không nhận profile/user selector từ query. SQL lọc ownership trước GROUP BY/order/TOP; service loại Admin counts khỏi Doctor/Patient và UI không render vùng global cho role cá nhân.

DTO tối thiểu, không reason/medical/PII/Chat, no-store/rate limit. Không persistent cache hoặc polling, account/sid đổi thì abort/clear. Không audit success mỗi lần xem; deniedAdmin request có thể ghi audit theo13 nên smoke riêng Audit__Enabled=false. Chưa authenticated/fullstack hoặc populatedSQLproof.
