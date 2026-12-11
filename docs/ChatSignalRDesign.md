# SignalR Chat — một Backend Instance

ChatHub /hubs/chat, tách NotificationHub, dùng hạ tầng JWT sid/session hiện có. Bốn phương thức: JoinConversation(conversationId), LeaveConversation(conversationId), StartTyping(conversationId), StopTyping(conversationId). IDs truyền string thập phân canonical. Join group conversation:{id}; không tự join mọi conversation.

Mười sự kiện: MessageReceived, MessageUpdated, MessageDeleted, MessageRead, ConversationUpdated, UnreadCountChanged, TypingStarted, TypingStopped, UserOnline, UserOffline. Payload tối thiểu conversationId, messageId?, userId?, readerUserId?, lastReadMessageId?; không text, tên người/file, attachment path, token hay session.

## Delivery và authorization

SignalRChatSender không broadcast tới group như bằng chứng quyền. Mỗi lần phát đọc conversation server-side, kiểm tra từng member theo quyền hiện tại, role/profile và account; sau đó từng connection phải chưa hết hạn, sid còn hợp lệ qua ITokenService.ValidateSessionAsync. Session không hợp lệ bị remove/abort. Tin/read/typing/presence chỉ gửi tới connection đã join. ConversationUpdated/UnreadCountChanged gửi tới tất cả connection hợp lệ của hai member, để list/header ở ngoài Chat vẫn cập nhật.

OnConnected dùng auth pipeline hiện có, claim sid/exp và profile có thể connect; prune session cũ của user. Hub methods revalidate trước dùng tài nguyên; StartTyping được throttle trước DB để giảm spam, không emit khi không được phép. CloseOnAuthenticationExpiration=true. Max hub input8192 vì hub chỉ truyền IDs, không upload qua hub.

JWT query chỉ được đọc và redacted ở đúng /hubs/chat và /hubs/chat/negotiate (cũng giữ hai route NotificationHub). Không nhận ở REST hoặc prefix giả. Middleware sửa QueryString/RawTarget trước logging phần sau, exact allowed browser Origin, 403 khi sai. Vẫn cần proxy tránh ghi query token trước ứng dụng; non-browser không Origin vẫn cần JWT/session. Production HTTPS/WSS.

## Presence, typing, nhiều tab

Registry in-memory thread-safe, tối đa1024connections,8/user,16conversationjoins/connection; không timer từng connection/message. User online khi còn ít nhất một session/connection hợp lệ; ngắt một tab không báo offline nếu tab khác còn. Presence REST chỉ cho hai member của conversation, không endpoint global.

Typing throttle1000ms/connection/conversation; client idle3000ms gửi stop; client expire5000ms nếu mất stop. Stop một tab không xóa typing còn hiệu lực của tab khác. Disconnect dọn registry; lost-stop tự hết hạn tối đa5giây phía UI. Presence/typing không chứng minh sẵn sàng tư vấn.

Presence API và outbound delivery đều kiểm tra session. Không có cơ chế tức thời đẩy logout/revoke tới mọi connection đang idle; phương thức/delivery/presence kế tiếp hoặc JWT expiry mới quan sát thay đổi. Online/Offline events chỉ là invalidation, UI fetch lại presence; không tin boolean client gửi. OnConnected online fan-out giới hạn100conversation gần nhất; conversation đang mở có REST presence fallback.

## Client

Shared factory connectPrivateHub tái sử dụng logic Notification: token mới nhất từ authRuntime, refresh single-flight hiện có, withCredentials, logNone, initial retry hữu hạn và automatic reconnect hữu hạn. Không giữ JWT cũ trong closure; identity=userId+sid. Một Chat connection/provider; không connect guest/Admin đơn lẻ. Cleanup off handlers/stop/abort khi logout/đổi session.

Reconnect join lại rồi đọc detail/latest, re-fetch tối đa10trang visible (300official message) để bắt edit/delete cũ, afterId catch-up tối đa5trang. Dedupe GUID+sender, hash/version/editedAt và tombstone chống event trùng/đến muộn. Không tự replay mutation; REST và nút đồng bộ vẫn dùng khi Hub disconnected.

Đã kiểm thử sender/registry với fake transports/tokens; chưa live authenticated WebSocket, revoke idle, reconnect mạng thật hoặc nhiều Backend Instance. Redis/backplane/distributed presence ngoài phạm vi.
