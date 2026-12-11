# Specialty Management API

## 12 endpoint

| Method | URL | Quyền | Request | Thành công |
|---|---|---|---|---|
| GET | /api/specialties | Public | Query | 200 PagedResult<SpecialtyDto> |
| GET | /api/specialties/{slug} | Public | Slug | 200 SpecialtyDetailDto |
| GET | /api/admin/specialties | AdminOnly | Query | 200 PagedResult<AdminSpecialtyDto> |
| GET | /api/admin/specialties/{id:int} | AdminOnly | Id | 200 AdminSpecialtyDetailDto |
| POST | /api/admin/specialties | AdminOnly | Name,Description | 201 AdminSpecialtyDetailDto,Location |
| PUT | /api/admin/specialties/{id:int} | AdminOnly | Name,Description | 200 AdminSpecialtyDetailDto |
| DELETE | /api/admin/specialties/{id:int} | AdminOnly | Không | 204 |
| PATCH | /api/admin/specialties/{id:int}/activate | AdminOnly | Không | 204 |
| PATCH | /api/admin/specialties/{id:int}/deactivate | AdminOnly | Không | 204 |
| PATCH | /api/admin/specialties/{id:int}/restore | AdminOnly | Không | 204 |
| POST | /api/admin/specialties/{id:int}/image | AdminOnly | multipart field file | 200 SpecialtyImageResponse |
| DELETE | /api/admin/specialties/{id:int}/image | AdminOnly | Không | 204 |

Public không yêu cầu token/verification, chỉ active/chưa xóa; inactive/deleted/missing trả404 chung. Admin cần Bearer/session/Role Admin hiện tại; service recheck actor. Không đổi11 auth và16 User Management API.

## Query

keyword: Name hoặc Slug, tối đa100. pageNumber mặc định1; pageSize10,1..100. sortDirection ASC/DESC. Public sortBy Name/DoctorCount, mặc định Name ASC. Admin sortBy Name/CreatedAt/DoctorCount, mặc định CreatedAt DESC; hỗ trợ isActive tùy chọn, isDeleted mặc địnhfalse; true chỉ xem deleted. Dùng cùng model để reuse, các cờ quản trị không ảnh hưởng public filter.

Id là tiêu chí phụ cùng chiều. Không lấy toàn bảng để lọc, không raw SQL từ keyword. DateTime hệ thống hiểu UTC (SQL datetime2 không tự chứa timezone).

Ví dụ:
```text
GET /api/specialties?keyword=tim-mach&sortBy=Name&sortDirection=ASC&pageNumber=1&pageSize=10
GET /api/admin/specialties?isDeleted=true&sortBy=CreatedAt&sortDirection=DESC
```

## Request/response giả lập

Create/Update:
```json
{"name":"Tim mạch","description":"Thông tin chuyên khoa dạng văn bản"}
```
Không nhận Slug/ImageUrl/IsActive/IsDeleted/DoctorCount từ body. Update chỉ Name/Description, giữ URL/ảnh/trạng thái. Tạo mặc định active, không yêu cầu bác sĩ hoặc ảnh.

Public list item: id,name,slug,imageUrl,doctorCount.
Public detail thêm description. DoctorCount là bác sĩ đủ active/link active/User active/chưa xóa/Role Doctor; không kiểm tra Email/lockout/slot trống.

Admin list: id,name,slug,imageUrl,doctorCount,activeDoctorCount,isActive,isDeleted,createdAt.
Admin detail thêm description,updatedAt,deletedAt (flat DTO).
Admin doctorCount là tổng DoctorId liên kết; activeDoctorCount là predicate công khai. Không phải số lượt khám hay lịch còn trống.

PagedResult:
```json
{"items":[],"pageNumber":1,"pageSize":10,"totalCount":0,"totalPages":0,"hasPreviousPage":false,"hasNextPage":false}
```
SpecialtyImageResponse:
```json
{"imageUrl":"/uploads/specialties/0123456789abcdef0123456789abcdef.png"}
```

Create và upload là2 request riêng. Nếu Create201 nhưng Upload lỗi, Specialty vẫn tồn tại, chỉ retry upload theo Id; không tự lặp create khi lỗi mạng/SQL chưa xác định.

## Errors

ProblemDetails từ middleware hiện có: status,title,detail,errorCode,traceId. Model binding invalid dùng ValidationProblemDetails an toàn.

| HTTP | ErrorCode/ý nghĩa |
|---|---|
| 400 | Validation; INVALID_SPECIALTY_IMAGE (rỗng/hỏng/traversal/pixel) |
| 401 | JWT/user/session không hợp lệ |
| 403 | Không Admin hoặc CSRF khi gọi auth API liên quan |
| 404 | SPECIALTY_NOT_FOUND; public không tiết lộ inactive/deleted |
| 409 | SPECIALTY_NAME_ALREADY_EXISTS |
| 409 | SPECIALTY_SLUG_ALREADY_EXISTS (hết candidate hoặc unique conflict ngoài quy ước) |
| 409 | SPECIALTY_DELETED |
| 409 | SPECIALTY_HAS_ACTIVE_DOCTORS |
| 409 | SPECIALTY_HAS_PENDING_APPOINTMENTS |
| 413 | SPECIALTY_IMAGE_TOO_LARGE |
| 415 | UNSUPPORTED_IMAGE_FORMAT |
| 429 | Rate policy nếu được áp dụng; không thêm limiter phân tán |
| 500 | Lỗi bất ngờ/SQL/storage/khóa không lấy được, detail an toàn |

Ảnh JPG/JPEG/PNG/WEBP <=5 MiB, request multipart tổng<=6 MiB, đầu raPNG<=1200×800. Content-Type client không quyết định format. Không nhận URL xóa từ client. Ảnh công khai, có thể cache1 ngày; không dành nội dung riêng tư.

Không có API Doctor list/assign hoặc Appointment. Không trả Doctor/User entity, password/token hay physical path. Không require Email verification.

