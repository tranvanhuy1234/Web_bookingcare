# SignalR cho thông báo

Hub /hubs/notifications có Authorize, không có method cho client gửi đến User bất kỳ, không nhận UserId/group từ query. SignalR server nằm trong ASP.NET Core shared framework, không thêm NuGet. Frontend dùng @microsoft/signalr 10.0.11 exact.

## Identity và quyền riêng tư

NotificationUserIdProvider lấy claim sub int dương. Registry in-memory quản lý ConnectionId, UserId, session-family sid, JWT expiry và Abort. Mỗi lần gửi, SignalRNotificationSender chỉ lấy kết nối của đúng User, kiểm tra expiry và ITokenService.ValidateSessionAsync trước khi gọi Clients.Client. Kết nối hết hiệu lực bị Abort/remove; nhiều tab và thiết bị hợp lệ cùng nhận invalidation.

JWT vẫn kiểm tra issuer/audience/signature/lifetime/algorithm và session qua AuthenticationSessionValidator hiện có khi kết nối. CloseOnAuthenticationExpiration=true chấm dứt kết nối khi token hết hạn. Không khẳng định logout-all làm đóng ngay mọi kết nối idle: server kiểm tra lại trước lần gửi tiếp theo hoặc đến expiry. Có race ngắn giữa kiểm tra session và gửi; do payload không chứa nội dung lịch hẹn và REST reauthorize nên không dùng event làm quyền xem.

Query access_token chỉ được JWT handler đọc từ HttpContext.Items do middleware đặt cho đúng Hub root/negotiate, không prefix mở rộng, không REST. Middleware loại token khỏi QueryString/RawTarget trước các middleware ứng dụng; Hosting.Diagnostics bị giới hạn Warning để tránh log URL request đầu vào. Proxy/hosting bên ngoài phải tự cấu hình redaction access_token và HTTPS; không bật HTTP tracing token. Origin phải khớp chính xác Frontend:AllowedOrigins; CORS hiện có vẫn áp dụng. Request không Origin vẫn cần JWT hợp lệ.

## Bốn event

| Event | Payload |
|---|---|
| NotificationReceived | { notificationId: "long-as-string" } |
| NotificationRead | { notificationId: "long-as-string" } |
| AllNotificationsRead | { notificationId: null } |
| UnreadCountChanged | { notificationId: null } |

Không có nội dung, người bệnh, email, lý do khám hoặc số đếm suy đoán trong event. Received fetch detail REST trước khi toast. Nếu SignalR gửi thất bại sau commit, không rollback publish/read. Mất event được bù bằng REST khi mở dropdown, về tab, login hoặc reconnect.

## Client và lifecycle

signalRService lấy JWT mới nhất từ authRuntime cho mỗi accessTokenFactory, refresh qua cơ chế single-flight/WebLocks sẵn có nếu token sắp hết hạn, kiểm tra lại identity UserId+sid sau await. Không lưu token/notification vào localStorage/sessionStorage.

Initial start tối đa ba lần (đợi 2s/5s), automatic reconnect tối đa ba nhịp 0/2s/10s; dừng khi 401/403, blocked, identity đổi hoặc unmount. Sau reconnect chỉ reload REST, không toast lịch sử. Logging SignalR None. useNotificationConnection chỉ mở một client trên mỗi NotificationSession đang active; StrictMode cleanup stop/off/abort client bị bỏ.

Logout/chuyển User hoặc sid remount session UI; abort request đọc, chặn response chậm, xóa list/count/toast, hủy retry/listeners. Từng tab có connection riêng; server invalidation sau read/read-all đồng bộ các tab qua REST. Không có exactly-once toast liên thiết bị.

## Kiểm chứng

Unit fake hub/token kiểm tra targeting, session revocation/expiry, payload chỉ ID và route/origin middleware. Smoke thật chưa JWT: negotiate401, origin sai403, query token REST không mở quyền. Chưa chứng minh handshake JWT thật, WebSocket qua proxy, expiry thực tế, revoke đa tab hoặc reconnect authenticated trên server. Browser preview chặn toàn bộ hub bằng mock401.

Tham khảo API ASP.NET Core10: [Authentication](https://learn.microsoft.com/en-us/aspnet/core/signalr/authn-and-authz?view=aspnetcore-10.0), [JavaScript client](https://learn.microsoft.com/en-us/aspnet/core/signalr/javascript-client?view=aspnetcore-10.0). Không dùng API refresh authentication của ASP.NET11.
## Tích hợp Review ở giai đoạn11

Review.Patient/Review.Doctor references dùng notificationId invalidation cũ và REST reviewrole riêng. Không ReviewHub/payload riêng tư mới. Creator luôn EmailStatus NotRequired. Review approval/reply transaction không gọi sender trước commit. Historical notice có thể404 nếu review không còn public/đã xóa; không bỏ qua authorization để mở từ notification. Kiểm chứng liveSignalR Review chưa chạy; xem Phase11Report.md.
