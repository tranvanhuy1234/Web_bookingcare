# Authentication API

Base /api/auth. Có11 endpoint nghiệp vụ và1 endpoint CSRF kỹ thuật. JSON camelCase; không serialize User entity hoặc TokenResult nội bộ.

| Method / URL | Request | Thành công | Danh tính |
| --- | --- | --- | --- |
| POST /register | fullName,email,phoneNumber?,password,confirmPassword | 201 RegisterResponse | Public, chỉ Patient |
| POST /login | email,password | 200 AuthResponse + refresh cookie | Public |
| POST /refresh | Không body, refresh cookie | 200 AuthResponse + cookie mới | Cookie hợp lệ |
| POST /logout | Không body | 204, xóa cookie | JWT hiện tại hoặc possession refresh cookie; idempotent |
| POST /logout-all | Không body | 204, thu hồi mọi phiên/xóa cookie | Bearer |
| POST /forgot-password | email | 200 MessageResponse chung | Public |
| POST /reset-password | email,token,newPassword,confirmPassword | 204, không auto-login | Reset token hợp lệ |
| POST /change-password | currentPassword,newPassword,confirmPassword | 204, yêu cầu login lại | Bearer |
| GET /me | Không body | 200 CurrentUserDto | Bearer + phiên hợp lệ |
| GET /sessions | Không body | 200 SessionDto[] tối đa100 family | Bearer, chỉ own sessions |
| DELETE /sessions/{sessionId} | GUID family trên route | 204, xóa cookie nếu current | Bearer, đúng chủ sở hữu |

GET /api/auth/csrf là endpoint kỹ thuật public, trả {requestToken}, đặt cookie antiforgery HttpOnly.

## Cookie, CSRF và CORS

Mọi mutation /api/auth (kể cả register/login/forgot/reset) phải có:
- Origin đúng Frontend:AllowedOrigins; Swagger same-backend origin chỉ được thêm ngoại lệ Development.
- Cookie antiforgery và header X-CSRF-TOKEN khớp.
- Bearer nếu endpoint yêu cầu. Khi lấy csrf phải gửi cùng danh tính Bearer dự định dùng cho mutation.

Refresh cookie BookingCare.Refresh: host-only, HttpOnly, Path=/api/auth, SameSite=Strict, expires phù hợp. HTTPS Secure; Production luôn Secure. Fetch credentials=include. Không gửi raw refresh trong body hoặc nhận nó trong JSON.

CORS chỉ origin cấu hình, AllowCredentials, không wildcard; expose WWW-Authenticate và Retry-After. Preferred dev model là Vite proxy /api.

## Response

RegisterResponse: userId,email,isEmailVerified,verificationEmailSent. Thêm message: “Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay.” isEmailVerified=false, verificationEmailSent=false (trường tương thích, không gửi thư). Frontend chuyển /login, không tự đăng nhập.

AuthResponse:
```json
{
  "accessToken": "<JWT-do-server-cap>",
  "expiresAt": "<UTC-expiration>",
  "user": { "id": 123, "fullName": "Bệnh nhân thử nghiệm", "email": "patient@example.invalid", "avatarUrl": null, "roles": ["Patient"] }
}
```

SessionDto: sessionId,deviceInfo,createdAt,expiresAt,isCurrent. Không token/hash. DeviceInfo chỉ hiển thị, không chứng minh danh tính.

MessageResponse: {message}. HTTP204 không có body. Errors: ProblemDetails/ValidationProblemDetails, safe detail/errorCode/traceId khi phù hợp, không stack/SQL/token.

## Status

400 validation/token reset sai/expired; 401 credentials/session/JWT invalid; 403 policy hoặc CSRF; 404 không có/không sở hữu session; 409 duplicate/concurrency; 429 limiter; 500 unexpected/database failures. Không đổi mọi lỗi SQL thành400.

Login credentials sai trả thông báo chung. Email duplicate trả409 chung nhưng vẫn có đánh đổi enumeration; forgot dùng cùng message cho known/unknown.

## Ví dụ Fetch (dữ liệu giả)

```javascript
const csrf = await fetch('/api/auth/csrf', { credentials: 'include' }).then(r => r.json())
const response = await fetch('/api/auth/register', {
  method: 'POST',
  credentials: 'include',
  headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf.requestToken },
  body: JSON.stringify({
    fullName: 'Bệnh nhân thử nghiệm', email: 'patient@example.invalid',
    phoneNumber: null, password: '<mat-khau-tu-15-den-128-ky-tu>', confirmPassword: '<cung-mat-khau>'
  })
})
```

Browser tự gửi Origin; script HTTP kiểm thử phải đặt Origin đúng. Không log body/token. Không gửi email/password giả này ra SMTP Internet.

## Swagger và kiểm chứng

Development /swagger có Bearer và Csrf security scheme. Lấy csrf qua GET, nhập requestToken vào Authorize/Csrf; nhập access token vào Bearer khi cần. Lấy lại csrf sau khi thay đổi danh tính. Cookie được browser giữ theo path/scheme.

Sau refactor:271 backend tests và8 E2E đạt;11 endpoint nghiệp vụ cộng GET csrf kỹ thuật. Hai endpoint verify-email/resend-verification đã xóa; token xác minh/validator/provider và route frontend không còn. Browser kiểm tra Register→Login ngay, F5, refresh, logout, password recovery và User Management. Endpoint /tests/policy chỉ là controller của test assembly, không có trong production.
