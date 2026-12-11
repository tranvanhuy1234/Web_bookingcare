# API quản lý người dùng

Base URL mặc định http://localhost:5000/api. Tất cả 16 endpoint yêu cầu JWT Bearer hợp lệ, tài khoản active/chưa xóa/chưa khóa và family phiên còn hiệu lực. AdminOnly còn được kiểm tra lại ở Application Service. Không dùng refresh cookie làm danh tính cho API này.

## Danh sách endpoint

| Method | URL sau /api | Quyền | Request | Thành công |
|---|---|---|---|---|
| GET | /users/me | Authenticated | Không | 200 UserProfileDto |
| PUT | /users/me | Authenticated | JSON FullName, PhoneNumber | 200 UserProfileDto |
| POST | /users/me/avatar | Authenticated | multipart/form-data, field file | 200 AvatarResponse |
| DELETE | /users/me/avatar | Authenticated | Không | 204 |
| GET | /users | AdminOnly | Query bên dưới | 200 PagedResult<UserListItemDto> |
| GET | /users/{id:int} | AdminOnly | Không | 200 UserDetailDto |
| PUT | /users/{id:int} | AdminOnly | JSON FullName, PhoneNumber | 204 |
| PATCH | /users/{id:int}/activate | AdminOnly | Không | 204 |
| PATCH | /users/{id:int}/deactivate | AdminOnly | Không | 204 |
| PATCH | /users/{id:int}/unlock | AdminOnly | Không | 204 |
| DELETE | /users/{id:int} | AdminOnly | Không | 204 |
| PATCH | /users/{id:int}/restore | AdminOnly | Không | 204 |
| GET | /roles | AdminOnly | Không | 200 RoleDto[] |
| GET | /users/{id:int}/roles | AdminOnly | Không | 200 UserRoleDto[] |
| POST | /users/{id:int}/roles | AdminOnly | JSON roleId | 201 |
| DELETE | /users/{id:int}/roles/{roleId:int} | AdminOnly | Không | 204 |

Thêm đúng 16 action nghiệp vụ. GET /api/auth/me và toàn bộ endpoint auth cũ giữ nguyên. Không có endpoint đổi Email/đặt mật khẩu hộ/tạo User/Role definition mới.

## Request và response giả lập

PUT /users/me hoặc PUT /users/42:
```json
{"fullName":"Nguyễn An","phoneNumber":"+84 912 345 678"}
```

UserProfileDto:
```json
{"id":42,"fullName":"Nguyễn An","email":"synthetic@example.invalid","phoneNumber":"+84 912 345 678","avatarUrl":null,"isEmailVerified":true,"roles":["Patient"],"createdAt":"2026-12-09T00:00:00","updatedAt":null}
```

POST /users/42/roles:
```json
{"roleId":1}
```

AvatarResponse:
```json
{"avatarUrl":"/uploads/avatars/0123456789abcdef0123456789abcdef.png"}
```

Ảnh đầu vào JPG/JPEG/PNG/WEBP, tối đa 5 MiB. Đầu ra PNG tối đa 512×512. Không gửi filename/path riêng cho DELETE.

GET /users?keyword=nguyen&roleId=3&isActive=true&isLocked=false&isDeleted=false&fromDate=2026-01-01T00:00:00Z&toDate=2026-12-31T23:59:59Z&sortBy=CreatedAt&sortDirection=DESC&pageNumber=1&pageSize=10

Keyword tìm tên/Email/điện thoại. Các filter tùy chọn; isDeleted mặc định false, true chỉ xem đã xóa. Ngày hiểu là UTC, bao gồm cả hai đầu. SortBy: Id, FullName, Email, CreatedAt, LastLoginAt. Phân trang:
```json
{"items":[],"pageNumber":1,"pageSize":10,"totalCount":0,"totalPages":0,"hasPreviousPage":false,"hasNextPage":false}
```

UserListItemDto: id/fullName/email/phoneNumber/avatarUrl/roles/isActive/isEmailVerified/isLocked/isDeleted/createdAt/lastLoginAt.
UserDetailDto: account (UserListItemDto), failedLoginAttempts, lockoutEnd, updatedAt, deletedAt, hasDoctorProfile, hasPatientProfile.
RoleDto: id/name/description. UserRoleDto: roleId/roleName/assignedAt/assignedByUserId.

## Lỗi

ProblemDetails gồm status/title/detail/errorCode/traceId cho lỗi nghiệp vụ. Model binding không hợp lệ trả ValidationProblemDetails, không echo payload hoặc exception. HTTP 401 challenge có WWW-Authenticate cho phép apiClient thử refresh một lần. HTTP 403 không refresh.

| HTTP | Điều kiện / ErrorCode thường gặp |
|---|---|
| 400 | Validation; RoleId, tên, phone, query sai; INVALID_AVATAR_FILE (rỗng/hỏng/pixel quá lớn/traversal) |
| 401 | Chưa đăng nhập, tài khoản hoặc family không hợp lệ |
| 403 | Không có Admin; service kiểm tra lại actor |
| 404 | USER_NOT_FOUND / ROLE_NOT_FOUND; URL ảnh không tồn tại |
| 409 | USER_DELETED, USER_HAS_PENDING_APPOINTMENTS, CANNOT_DEACTIVATE_SELF, CANNOT_DELETE_SELF, LAST_ADMIN_PROTECTED |
| 409 | ROLE_ALREADY_ASSIGNED, ROLE_NOT_ASSIGNED, LAST_ROLE_PROTECTED, CANNOT_REMOVE_OWN_ADMIN |
| 409 | DOCTOR_PROFILE_REQUIRED, PATIENT_PROFILE_REQUIRED, ConcurrencyConflict |
| 413 | INVALID_AVATAR_FILE, quá 5 MiB; giới hạn multipart tổng 6 MiB |
| 415 | INVALID_AVATAR_FILE, đuôi hoặc định dạng thực tế không được hỗ trợ |
| 429 | Rate limit nếu policy tương ứng áp dụng; tái sử dụng limiter auth hiện có |
| 500 | Lỗi lưu trữ/SQL không dự kiến, thông báo an toàn |

Không log JWT, file bytes, password/token/hash, Cookie hoặc request chứa thông tin cá nhân. Request quản trị dùng Bearer theo apiClient; CSRF cookie/header giai đoạn 4 tiếp tục chỉ áp dụng endpoint auth dùng cookie.

Sau refactor Email verification: bộ lọc isEmailVerified không còn trong API; các thuộc tính isEmailVerified trong response giữ để tương thích dữ liệu, không chặn truy cập. Không còn trạng thái UI Unverified. 16 endpoint User Management giữ nguyên.

