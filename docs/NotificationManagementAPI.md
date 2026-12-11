# Notification REST API

Base: /api/notifications. Cả 5 endpoint yêu cầu Bearer JWT và session hợp lệ; Patient/Doctor/Admin dùng cùng API cá nhân, Admin không được đọc hộ User khác. Không có query UserId hợp lệ để mở rộng quyền. Response NoStore. Lỗi dùng ProblemDetails hiện có.

| Method | Path | Kết quả |
|---|---|---|
| GET | / | PagedResult<NotificationDto>, 200 |
| GET | /{id:long} | NotificationDto, 200; không thấy/khác chủ/draft: 404 |
| GET | /unread-count | { "unreadCount": 3 }, 200 |
| PATCH | /{id:long}/read | 204, idempotent, giữ ReadAt đầu |
| PATCH | /read-all | 204, chỉ unread đang visible của User hiện tại |

Query GET list: pageNumber=1, pageSize=20 (tối đa 100), isRead=true/false, type=0..9, fromDate/toDate dạng yyyy-MM-dd. Sắp PublishedAt DESC, Id DESC. Khoảng ngày theo ngày công bố tại timezone phòng khám. Type không hợp lệ, ngày đảo/biên tràn hoặc phân trang sai trả 400. Sai định dạng binding trả 400. Không JWT/session hết hiệu lực trả 401.

Ví dụ DTO (id bắt buộc chuỗi, không parse thành Number):

```json
{
  "id": "9223372036854775807",
  "type": 1,
  "title": "Lịch khám đã được xác nhận",
  "content": "Vui lòng kiểm tra chi tiết trong tài khoản.",
  "isRead": false,
  "readAt": null,
  "appointmentId": 51,
  "referenceType": "Appointment.Patient",
  "referenceId": "51",
  "createdAt": "2026-12-10T01:00:00Z",
  "publishedAt": "2026-12-10T01:00:10Z"
}
```

Ví dụ minh họa, không phải dữ liệu được seed. Datetime DB mang nghĩa UTC dù serializer có thể xuất không hậu tố Z; frontend xử lý UTC trước khi hiển thị giờ Việt Nam. PagedResult dùng items/pageNumber/pageSize/totalCount/totalPages/hasPreviousPage/hasNextPage theo contract chung.

ReadAll không ép client count=0: request đọc lại count sau commit có thể thấy thông báo mới đến đồng thời. SignalR NotificationRead/AllNotificationsRead và UnreadCountChanged chỉ yêu cầu client đọc REST lại. Không trả EmailStatus/RetryCount/DeduplicationKey hoặc thông tin tài khoản nhạy cảm.

Hub riêng /hubs/notifications; xem SignalRDesign.md. Swagger đã kiểm tra đủ 5 action; tất cả gọi chưa xác thực trả 401. Chưa gọi đọc/ghi bằng tài khoản thật trong giai đoạn này.
