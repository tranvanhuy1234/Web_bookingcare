# Chat Management — giai đoạn 12

Chỉ triển khai Appointment Chat, đúng hai tài khoản Patient/Doctor khác nhau. Không Direct Chat, Group Chat, Admin đọc nội dung, broadcast nội dung, Audit Log hoặc schema mới.

## Quyền và trạng thái

ChatAuthorizationService dùng UserManagementGuard đọc tài khoản hiện tại, repository đọc role/profile hiện tại, Appointment owner và ConversationMember. Admin đơn lẻ không được truy cập. Hai member phải đúng hai UserId của Appointment, không LeftAt. Không dùng group SignalR làm authorization.

| Trạng thái | Tạo mới/gửi/sửa/thu hồi/typing | History/read/archive/mute |
|---|---|---|
| Pending, Confirmed, Completed | Có, khi hai bên đủ điều kiện và conversation active | Có |
| Cancelled, Rejected, NoShow, Rescheduled | Không | Có với thành viên hợp lệ |
| Conversation inactive | Không | Có |
| Profile ngừng hoạt động | Không ghi/realtime; cho chủ sở hữu xem lịch sử nếu tài khoản và role còn hợp lệ | Có |
| Account inactive/deleted/locked, mất role/profile hoặc không phải owner/member | Không | Không |

CreateOrGet trả 201 khi mới, 200 khi đã tồn tại. Eligibility GET không tạo dữ liệu. Conversation đã có vẫn mở lại được khi Appointment đóng. Tạo đúng hai member trong cùng transaction, unique AppointmentId hiện có chống trùng.

## Trách nhiệm và luồng

- Application: ConversationService, MessageService, ChatAuthorizationService, ChatRules, ChatWrite, ChatNotificationHandler; chỉ interface persistence, storage và realtime.
- Infrastructure: ConversationRepository/MessageRepository query có scope, cursor, projection; validator file; private local storage; bounded presence registry; nhận diện lỗi SQL.
- API: ConversationsController, MessagesController, ChatHub, SignalRChatSender; auth, transport, binding, streaming và DI.
- Frontend: provider dùng chung, services, hooks và các component chuyên trách.

Gửi mới: validate payload -> đọc quyền -> khóa transaction -> revalidate session/quyền -> dedup -> kiểm tra reply -> insert/save lấy ID -> cập nhật LastMessageAt/unarchive người nhận -> tạo notice nếu không mute -> save/commit -> gửi event chỉ chứa ID -> trả DTO. Không gọi network bên trong transaction.

Conversation list lọc keyword theo tên người còn lại/mã lịch, archive mặc định false, optional unread, paging server; sắp LastMessageAt ?? CreatedAt DESC rồi Id DESC. Card có preview và count từ correlated SQL projection, không query từng card. Preview tin cuối có thể là tombstone; edit/delete/read/retry không nâng LastMessageAt.

Archive/mute chỉ đổi member hiện tại, idempotent. Nhận tin mới bỏ archive người nhận. Mute không xóa unread hoặc ngăn Chat event; không tạo notification cho tin mới, không backfill khi unmute.

## Tin nhắn và read receipt

Text thuần Unicode, trim, không rỗng, tối đa 4000 UTF-16 code units theo .NET/JS; React render text, không HTML. Sender lấy từ server. Reply chỉ tới tin còn sống trong cùng conversation. Edit chỉ text, chủ gửi, trong 15 phút, ExpectedVersion hash; no-op giữ EditedAt. Delete tạo tombstone cho mọi loại tin trong 15 phút, giữ nội dung DB để thỏa constraint hiện có, DTO ẩn content/attachment/reply. Quote tới target đã xóa cũng được redacted.

GUID khác rỗng, unique SenderId + ClientMessageId hiện có. Cùng GUID khác conversation/type/reply/payload gây 409. Retry sau edit/delete trả trạng thái hiện tại khi original payload không còn biết, không tạo lại/khôi phục. Retry không sinh notice/event/cập nhật last activity.

Read cursor phải thuộc conversation, kể cả tombstone; monotonic, không giảm. Unread chỉ đếm tin người khác chưa deleted và ID lớn hơn watermark, bao gồm conversation archived/muted. Không tăng/giảm count đoán ở client.

Tham chiếu: [API](ChatManagementAPI.md), [Concurrency](ChatConcurrencyDesign.md), [SignalR](ChatSignalRDesign.md), [File storage](ChatFileStorageDesign.md), [Frontend](FrontendChatManagement.md), [báo cáo A–R](Phase12Report.md).
