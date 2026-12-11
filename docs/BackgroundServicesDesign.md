# Hai background worker thông báo

NotificationDispatchWorker công bố draft đến hạn. EmailNotificationWorker gửi email đã published và còn hợp lệ. Cùng nền NotificationWorkerLoop, chỉ giữ IServiceScopeFactory, NotificationOptions, TimeProvider, logger; không inject scoped repository/DbContext vào singleton.

EnableHostedWorkers=false mặc định: worker kết thúc trước khi tạo scope, không truy cập DB. Email worker còn yêu cầu EnableEmailNotifications=true. Test disabled worker dùng strict scope fake không cho phép bất kỳ lời gọi nào.

Khi được người vận hành bật với dữ liệu được phép:

1. Fresh scope đọc IDs đủ điều kiện, BatchSize=50, tối đa100.
2. Dispose scope đọc; từng ID distinct có scope riêng.
3. Re-read eligibility ngay trước publish/send.
4. Lỗi một item không làm bỏ item còn lại; không dùng lại UoW bị rollback/lỗi.
5. Kết thúc batch mới Delay bằng TimeProvider/cancellation rồi bắt đầu vòng tiếp.
6. Tắt host hủy delay/SMTP qua cancellation token. Không fire-and-forget, không Task.Run song song, không log vòng rỗng.

DispatchIntervalSeconds=10; EmailProcessingIntervalSeconds=60. Retry email tối đa một lần/ID/mỗi chu kỳ; không while retry trong processor. Các candidate đã lọc status/time/user/reminder trước Take nên draft không còn hợp lệ không chiếm batch.

Dispatcher: Begin transaction -> Administration lock -> kiểm tra draft đến hạn và reminder hợp lệ -> PublishedAt -> Save -> Commit -> SignalR ngoài transaction. Read API cũng commit trước SignalR. Email: re-read -> policy -> SMTP ngoài transaction -> lưu status một lần.

Chỉ một instance backend, không Redis, Hangfire, Quartz, broker hoặc distributed lock cho email. Không bảo đảm exactly-once, xem EmailNotificationDesign.md. Không chạy worker với BookingCareDB trong kiểm chứng giai đoạn10.
