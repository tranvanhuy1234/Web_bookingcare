# Frontend Notification Management

NotificationProvider nằm trong AuthProvider/BrowserRouter và bao App. NotificationSession key theo UserId+JWT sid; remount UI bảo vệ dữ liệu khi logout/chuyển phiên. Một connection/từng session/tab, không mở riêng trong Header hay các layout.

| Thành phần | Trách nhiệm |
|---|---|
| NotificationContext | latest8, unreadCount REST, loading/error, revision, toast dedup |
| NotificationBell | badge99+, mở/đóng, outside click/Escape/focus |
| NotificationDropdown | recent8, lọc recent unread, Đọc tất cả, Xem tất cả |
| NotificationItem | icon/type/title/content/time/read, click đánh dấu rồi điều hướng |
| NotificationList | nhóm Today/Yesterday/Older trên đúng trang hiện tại |
| NotificationFilters | read/type/ngày công bố |
| NotificationsPage | /notifications protected, page20, pagination/backend filters |
| NotificationToast |5giây, tối đa3, đóng không đánh dấu đọc |
| useNotifications/useNotificationList/useNotificationConnection | truy cập state/list riêng/kết nối |
| notificationService/signalRService |5 REST và Hub lifecycle |

Header chung bao các portal có bell, các layout Patient/Doctor/Admin có link trung tâm. Route chung dùng MainLayout, không ép người nhiều role vào portal ưu tiên cao nhất. notificationRouteUtils dựa ReferenceType Patient/Doctor/Admin và role còn có; AppointmentNoShow hỗ trợ Patient/Doctor. Chỉ dùng AppointmentId int hợp lệ, không đi URL từ Content. Target API vẫn kiểm tra quyền/tình trạng tài nguyên.

UnreadCount không suy ra từ trang8/20 items. Mọi event, read/read-all, login/reconnect/open/focus đều có thể reload count REST (event debounce150ms). Không cộng1 từ Received, không ép0 sau readAll. Không polling ngắn. Request mới abort request cũ và có generation guard. Event là tín hiệu, phải fetch detail trước toast. Id chuỗi long giữ nguyên toàn luồng.

Mỗi notificationId chỉ toast một lần/từng phiên giao diện; Set giới hạn5000, khi đạt giới hạn ngừng tạo toast mới thay vì xóa ID cũ gây duplicate. List/count vẫn reload. Không toast lịch sử khi login/reconnect. Không âm thanh/browser push/OS permission. Text React thuần, không dangerouslySetInnerHTML.

Logout/chuyển identity abort REST/toast requests, stop/off SignalR, hủy reconnect/timer và clear memory. SignalR token factory lấy authRuntime mới nhất và refresh qua cơ chế cũ; không lưu thông báo/token vào localStorage. authReturnUrl chỉ mở thêm /notifications chính xác cho login/register/public redirect, giữ allow-list đường về booking hiện có và chặn URL ngoài.

Fallback: khi mất realtime vẫn đọc REST và tải lại thủ công. Dropdown unread chỉ lọc8 bản gần nhất, có nhãn rõ; lọc toàn bộ unread ở trung tâm thông báo. Trong lúc load hoặc lỗi, hiển thị loading/alert/empty; PATCH không tự replay khi401.

Preview an toàn: node scripts/Preview-NotificationUI.mjs khi Vite đang chạy. Script dùng Chromium đã có, chặn toàn bộ /api và /hubs bằng mock; kiểm tra login-return, center/bell/dropdown/readAll và overflow390/1440. Không phải fullstack/SQL/SMTP/SignalR thật.
