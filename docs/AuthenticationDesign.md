# Authentication — cập nhật bỏ xác minh Email bắt buộc

## Kiến trúc và phạm vi

AuthController xử lý HTTP/cookie, gọi ba application service. AuthService đăng ký/đăng nhập/me/bootstrap; TokenService quản lý phiên/rotation; AccountSecurityService quản lý mật khẩu và Email khôi phục. Service dùng repository/UoW và security abstraction, không HttpContext hoặc EF. Infrastructure triển khai PasswordHasher, JWT, token ngẫu nhiên, Data Protection, SMTP và AuthSecurityStore. API là composition root.

Giữ nguyên 19 entity/bảng, 8 migration; không Identity schema, EmailVerificationTokens hoặc migration mới. User Management giai đoạn5 được giữ nguyên; không thêm module mới.

## Đăng ký và mật khẩu

Đăng ký công khai luôn Patient, bỏ qua field role không thuộc DTO. User/UserRole/Patient được stage và lưu trong một SaveChanges nguyên tử. Email trim + FormKC + uppercase invariant làm NormalizedEmail; unique constraint là hàng rào cuối cho đăng ký đồng thời, không chỉ EmailExists. Email duplicate trả 409 với thông báo chung; status này vẫn cho phép suy đoán email tồn tại, là đánh đổi UX được ghi nhận.

FullName tối đa100, email255, phone20. Mật khẩu 15–128 ký tự, giữ khoảng trắng và Unicode, không ép bộ chữ hoa/số/ký tự. Có denylist local gồm các mật khẩu dài phổ biến và từ chối chuỗi chỉ lặp một ký tự; đây chưa phải bộ dữ liệu compromised-password đầy đủ.

Infrastructure bọc ASP.NET Core PasswordHasher<User>, iteration210000, salt do thư viện quản lý, hỗ trợ SuccessRehashNeeded. Không SHA-256 đơn thuần cho mật khẩu. SHA-256 chỉ dành token ngẫu nhiên entropy cao. Không có password mặc định.

## Login, lockout và thời gian

Login tìm normalized email, mở transaction, khóa theo User, đọc lại user/roles và xác minh mật khẩu. Unknown user chạy dummy password verification để giảm chênh lệch thời gian rõ rệt; không tuyên bố timing hoàn toàn giống nhau.

Năm lần sai liên tiếp khóa15 phút; counter được cập nhật dưới cùng SQL lock, không lost update. Hết khóa reset counter trước lần thử mới. Email chưa xác minh không cản đăng nhập. Inactive/deleted/locked bị từ chối bằng401 chung. Thành công reset counter, cập nhật LastLoginAt, tạo family mới và commit trước khi trả response.

Thời gian hệ thống UTC qua TimeProvider. Options giới hạn: access15 phút, refresh7 ngày, family tối đa30 ngày, reset15 phút; không có secret yếu mặc định.

## JWT và kiểm tra phiên

HS256 qua thư viện IdentityModel; secret ngẫu nhiên ít nhất64 byte, issuer/audience/signature/lifetime/algorithm được kiểm tra, clock skew15 giây. Claims: sub, jti, sid, role, iss, aud, iat, exp. Không hash/password/refresh token/dữ liệu sức khỏe.

Mỗi request bảo vệ kiểm tra user active/chưa deleted/không locked và family thuộc đúng user, còn active/chưa quá hạn tuyệt đối. JWT thiếu sub/sid/jti/iat bị từ chối. DB không xác minh được thì không cho truy cập. Roles trong principal được xây lại từ DB, không tin role cũ trong JWT. Request đã được xác thực trước khi thu hồi commit có thể đang chạy; cơ chế này không hủy tác vụ nghiệp vụ đã bắt đầu.

## Refresh và replay

Refresh raw là Base64URL của32 byte CSPRNG; DB chỉ hash SHA-256 hex. TokenFamilyId là một phiên, mỗi login family mới. Thời điểm gốc là MIN(CreatedAt) của family; không xóa root/chuỗi rotation làm mất tuổi phiên hoặc replay evidence.

Refresh dưới user lock: đọc lại token, kiểm tra expiry/revocation/user/family, tạo replacement cùng family, revoke token cũ, liên kết ReplacedByTokenId, save/commit nguyên tử. Expiry mới không vượt root+30 ngày.

Token đã có replacement mà được dùng lại là replay: revoke toàn family, commit revocation, trả401 và xóa cookie. Log kỹ thuật chỉ chứa event RefreshReplay, không token/hash. Hai refresh đồng thời: nhiều nhất một trả thành công; strict replay có thể thu hồi cả family vừa được request đầu xoay. Không có grace window; mất response hoặc client không phối hợp có thể cần login lại.

## Đồng thời và transaction

AuthSecurityStore dùng SQL Server sp_getapplock, resource BookingCare:Auth:User:<id>, Exclusive, Transaction owner, timeout10 giây. Login/refresh/logout/revoke/reset/change/forgot dùng cùng UoW transaction và user lock khi sửa dữ liệu. Các thao tác revoke set-based nằm trong transaction của caller, không tự Save.

Refresh đợi LogoutAll/Reset commit sẽ thấy revocation; login đọc mật khẩu mới sau reset. Login bằng credentials hợp lệ bắt đầu sau logout-all có thể tạo phiên mới, đúng thứ tự tuyến tính hóa. Không chỉ dựa vào ReadCommitted hoặc kiểm tra tồn tại. Không thêm rowversion/cột.

## Email, reset và phiên

Không còn API/token/template/config Email verification. IsEmailVerified vẫn tồn tại, giữ nguyên giá trị cũ và false khi tạo tài khoản mới; không dùng để cấp quyền. Data Protection vẫn phục vụ CSRF/cookie, giữ key ring và DPAPI.

Forgot có thông báo trung tính, không tiết lộ tài khoản tồn tại và không khẳng định gửi thư thành công. Reset token chỉ hash, đúng user, chưa used/revoked/expired. Reset dưới user lock cập nhật hash, đánh dấu UsedAt, revoke các reset token khác và mọi phiên trong cùng transaction; reset counter/lockout, không mở lại inactive/deleted, không auto-login. Change cần current password và current user, revoke toàn phiên rồi yêu cầu login lại.

Email khôi phục mật khẩu gửi sau commit, không giữ transaction chờ SMTP. Register không gọi SMTP, không tạo verification token; trả201 cùng thông báo có thể đăng nhập ngay, không auto-login. VerificationEmailSent giữ false để tương thích response. SMTP không bắt buộc hợp lệ tại startup; sender kiểm tra cấu hình khi gửi Password Recovery, giữ yêu cầu TLS ngoài local Development và ghi lỗi an toàn khi không gửi được. SMTP acceptance không chứng minh email đã được người nhận đọc.

Sessions trả tối đa100 family còn phù hợp, không từng token lịch sử/hash. Logout hiện tại idempotent, dùng JWT hoặc possession refresh cookie khi access hết hạn. LogoutAll/revoke session kiểm tra current user và ownership. Admin không có bypass phiên người khác.

## Lưu token và giới hạn

Access chỉ ở memory; refresh HttpOnly cookie Path=/api/auth, host-only, SameSite Strict, Secure với HTTPS và luôn Secure production. Development HTTP là ngoại lệ có chủ đích. Same-site/Vite proxy được hỗ trợ; không tự cấu hình cross-site SameSite=None.

Chưa MFA/IdP, distributed limiter, production threat assessment hoặc toàn bộ tiêu chuẩn bảo mật y tế. Xem Security.md và Phase4Report.md, đặc biệt sự cố test factory tạo dữ liệu giả trong database chính.
