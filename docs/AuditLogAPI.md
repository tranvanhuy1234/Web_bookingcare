# Audit Log API — hai endpoint chỉ đọc

Base /api/admin/audit-logs. Cần Bearer JWT, session/account/role Admin hiện tại, AdminOnly policy và service guard. Patient/Doctor/Guest không có quyền. Responses no-store. Rate limiter auth hiện có áp dụng; không endpoint ghi hoặc export.

## GET /api/admin/audit-logs

| Query | Quy tắc |
|---|---|
| keyword | Tối đa100ký tự, tìm actor name/UserId/action/entityName/entityId/correlation; không snapshot fulltext |
| userId | int dương, actor chứ không target |
| action/entityName/entityId | Exact filter, tối đa100ký tự |
| fromDate/toDate | yyyy-MM-dd; ngày phòng khám Asia/Ho_Chi_Minh, bao gồm ngày kết thúc |
| isSuccess | true/false; không suy từ HTTPstatus |
| correlationId | Exact filter tối đa100ký tự |
| sortDirection | asc/desc, mặc địnhdesc |
| pageNumber | Mặc định1, offset hợp lệ |
| pageSize | Mặc định AuditOptions.DefaultPageSize20, max100 |

Từ10/12/2026 đến12/12/2026 -> CreatedAt >=09/12/2026 17:00UTC và <12/12/2026 17:00UTC. Không dùng timezone server. FromDate<=ToDate, chặn boundary không thể đổi ngày an toàn. Current clinic Vietnam UTC+7 không DST; quy tắc cố định cho module này, không sửa Schedule date logic.

Sort trước paging: CreatedAt DESC,Id DESC hoặc cùng ASC. Query parameterized EF; Count và page queries, không N+1 và không tải toàn bộ bảng. Snapshot không nằm list projection.

Ví dụ:
```text
GET /api/admin/audit-logs?entityName=Appointment&isSuccess=true&pageNumber=1&pageSize=20
GET /api/admin/audit-logs?userId=30&fromDate=2026-12-10&toDate=2026-12-12&sortDirection=asc
```

Response PagedResult: items, pageNumber, pageSize, totalCount, totalPages, hasPreviousPage, hasNextPage. Mỗi item:
id STRING decimal bigint; userId int?; actorDisplayName; action; entityName?; entityId?; isSuccess; httpMethod?; statusCode?; correlationId?; createdAt UTC.

## GET /api/admin/audit-logs/{id:long}

Ví dụ /api/admin/audit-logs/9007199254740993. Không chuyển ID sang JavaScript Number.

Detail trả các field list cộng:
oldValues/newValues: JSON object được mã hóa thành string, hoặc null;
ipAddress?, userAgent đã chuẩn hóa product/version?, requestPath đã làm sạch?.
Client JSON.parse có guard, không raw fallback khi JSON lỗi.

Ví dụ:
```json
{
  "id":"9007199254740993",
  "userId":30,
  "actorDisplayName":"Quản trị viên hiện tại",
  "action":"Entity.Deactivated",
  "entityName":"User",
  "entityId":"10",
  "oldValues":"{\"IsActive\":true}",
  "newValues":"{\"IsActive\":false}",
  "httpMethod":"PATCH",
  "statusCode":null,
  "isSuccess":true,
  "correlationId":"11111111111111111111111111111111",
  "createdAt":"2026-12-10T17:00:00"
}
```

Tên actor là tên hiện tại, user deleted có label riêng. Nullactor không mặc định hệ thống. Không trả password/token/medical/chat/reviewtext kể cả dữ liệu lịch sử chứa chúng.

## Status và lỗi

200 thành công;400 INVALID_AUDIT_QUERY/INVALID_DATE_RANGE/INVALID_SORT_DIRECTION/INVALID_PAGE_SIZE;401 thiếu hoặc session không hợp lệ;403 không phải Admin;404 AUDIT_LOG_NOT_FOUND;429 RateLimited;500 lỗi hệ thống qua ProblemDetails an toàn. Binding sai format có validation400 chung theo API convention.

X-Correlation-ID là trace do server tạo; client header cùng tên bị bỏ qua. Không cập nhật AuditLog sau response để thêm StatusCode, không tạo event thứ hai chỉ vì muốn HTTPstatus. Không POST/PUT/PATCH/DELETE/Clear/Export API.
