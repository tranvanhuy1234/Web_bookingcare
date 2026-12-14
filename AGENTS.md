# BookingCare — quy tắc kiểm thử

Đọc `docs/TestingGuide.md` trước khi kiểm thử hoặc bổ sung test ở bất kỳ giai đoạn nào.

- Không tạo database test riêng, SQL Server container, backup/bản sao cho test hoặc SQLite file; không cài thêm browser/tool lớn khi chưa được yêu cầu.
- Không chuyển test ghi dữ liệu sang BookingCareDB; không tự migrate/reset/drop/dọn dữ liệu.
- Giữ mã nguồn SQL integration/E2E nhưng không bỏ các guard để chạy lại. SQL integration luôn Skip; E2E launcher/config đang bị chặn.
- Mặc định dùng unit/metadata/DI không kết nối SQL, backend/frontend build và frontend unit/lint.
- Chỉ kiểm tra API/database hiện có bằng thao tác đọc; thao tác ghi cần dữ liệu được người dùng cho phép.
- Báo test không chạy là không chạy/Skipped. Mock không chứng minh constraint/transaction/concurrency SQL Server.
- Không tự xóa database, backup, source, migration, dependency hoặc artifact chứa dữ liệu; cần xác nhận chính xác trước khi dọn.
- Không tự triển khai giai đoạn tiếp theo nếu người dùng chưa yêu cầu; giai đoạn 14 đã được yêu cầu rõ trong phiên này; không tự triển khai giai đoạn 15.
- Giai đoạn10: Notification:EnableHostedWorkers=false và EnableEmailNotifications=false khi kiểm tra API; không tự publish/send trên dữ liệu chính. Chỉ bật với dữ liệu/recipient được người dùng cho phép.
- Không báo mock SignalR/SMTP/preview UI là live authenticated/fullstack. Xem docs/Phase10Report.md và docs/EmailNotificationDesign.md.
- Giai đoạn11: chỉ kiểm tra Review/Rating bằng unit/fake/metadata, public GET hoặc preview mock. Không tạo Appointment Completed/Review giả bằng SQL, không đổi clock hệ thống. Xem docs/Phase11Report.md.
- Giai đoạn12: Chat chỉ kiểm thử unit/fake/metadata, preview mock hoặc API/SQL chỉ đọc; không tự upload/gửi chat/tạo session/dọn file thật. PDF/Office phức tạp bị từ chối; UoW outcome chưa rõ phải giữ file. Xem docs/Phase12Report.md và docs/ChatFileStorageDesign.md. Dừng12, chờ yêu cầu mới trước13.

- Giai đoạn13: Audit bật có thể ghi cả login/refresh và Admin/private denied request. Không dùng các request đó như kiểm tra chỉ đọc trên DB thật. Smoke riêng tiến trình Audit__Enabled=false, worker/emailfalse, báo rõ giới hạn. Không sửa/xóa/retention AuditLogs; không tạo fake audit data. Xem docs/Phase13Report.md; dừng13, chờ yêu cầu mới trước14.

- Giai đoạn14: Dashboard chỉ đọc, không thêm Appointment/data giả để đối chiếu số liệu. Giữ Audit và workers/email theo quy tắc smoke ở13; fake/ToQueryString/preview không chứng minh aggregate trên SQL có dữ liệu hoặc fullstack. Xem docs/Phase14Report.md; dừng14, chờ yêu cầu mới trước15.
