# Frontend Chat

Route /chat và /chat/:conversationId dưới ProtectedRoute + Patient/Doctor RoleRoute. Admin đơn lẻ không có Chat menu; Header badge dùng optionalcontext. AuthProvider -> NotificationProvider -> ChatBoundary lazy -> ChatProvider dùng chung toàn phiên. Guest/Admin không tải provider/chat bundle. Không token/file/message cache trong localStorage/sessionStorage.

## Thành phần

ChatPage gồm ConversationList, ChatHeader/OnlineStatus, MessageList/MessageBubble/MessageStatus/MessageActions, MessageComposer/AttachmentPicker, ReplyPreview, ImageMessage, FileMessage, TypingIndicator, ChatInfoPanel, ChatUnreadBadge. Provider điều phối server state, optimistic state, unread và Hub; services giữ endpoint/auth/cancellation; hooks giữ connection và scroll. CSS responsive ba vùng desktop, list/window riêng mobile, plaintext wrap an toàn.

Conversation search debounce400ms, filter/archive/unread và page ở server. List loading/error/empty/reload; message loading/error/retry, read-only rõ ràng. Peer/status/Appointment link và prefs ở info panel. Eligibility chỉ GET khi mở Appointment, POST tạo/mở sau click. Không tự tạo conversation khi render.

## Memory, async, optimistic

Tối đa300messages trong cửa sổ gồm pending; tối đa5pending/failed, metadata reconciliation map<=600, một image blob. Không list toàn bộ lịch sử, không tải ảnh tự động hoặc giữ File vô hạn qua các conversation. Một clock provider30giây để hết quyền nút15phút, không timer/message.

Mỗi send tạo crypto.randomUUID một lần, optimistic Sending -> official Sent hoặc Failed/unknown. Retry giữ GUID và payload gốc, không auto retry mutation/401; khác SenderId cùng GUID không gộp nhầm. Dedupe sender+GUID, sort BigInt, không Number(id); official thắng optimistic, tombstone không bị event cũ revive, EditedAt chống edit cũ. Không set unread=0 vì đã mở Chat.

Đổi conversation tăng epoch, abort reads/writes/upload, leave group, xóa drafts/messages/pending/preview/typing. Logout/đổi sid remount session, stopHub/off handlers, abort requests, clear timers/state/objectURLs. Abort không chứng minh server chưa commit; gửi lại sau lỗi chưa biết dùng GUID cũ. Bỏ pending khi rời cửa sổ là giới hạn in-memory; không có persistent outbox.

Reconnect join rồi REST authoritative, reload list/count/detail/presence và re-fetch visible pages để reconcile old edit/delete. Catch-up bounded; nút Đồng bộ lại dùng khi Hub không kết nối. Mỗi response cần epoch/selected identity còn hợp lệ; list/count có generation, message event detail có generation map. Profile/ownership bị từ chối thì xóa private view.

## Read, scroll và attachment

IntersectionObserver root message list, intersectionRatio>=0.8, document visible và focus mới PATCH watermark, chỉ officialIDs. Nhận event, mở route hoặc tải history không tự mark read. Mark ref monotonic, server tính count trả lại; receipt theo otherLastReadMessageId, không suy ra từ online.

Gần đáy mới autoscroll tin mới; ở trên hiện Tin nhắn mới; load older giữ anchor theo scrollHeight. Cửa sổ bounded có thể bỏ đầu/cuối lịch sử khi chuyển vùng; đồng bộ lại để trở về cửa sổ mới nhất. Date headers theo Asia/Ho_Chi_Minh.

Composer Enter gửi, Shift+Enter xuống dòng, không gửi khi IME composing; file picker không auto send, một file, xác nhận click gửi. Kiểm tra sơ bộ frontend, backend vẫn quyết định. Draft phục hồi khi bị từ chối trước enqueue. Text không dangerouslySetInnerHTML.

Ảnh fetch blob qua apiClient responseType=blob với Authorization mới nhất; không img URL token. Một preview, revoke/abort. File tải sau click, attachmentfilename và blob download, revoke. Delete/tombstone không còn action/file/content cũ.

## Notifications

Chat unread độc lập notification count. NewMessage generic reference Conversation dẫn tới /chat/stringId, safe login return được allowlist. Khi thông báo đến, lấy detail có quyền và đọc conversation muted trước toast; Chat policy suppress khi đang xem đúng conversation, visible/focused. Vẫn refresh notification list/count, không tự đánh dấu notification đã đọc. Mute không cản Chat delivery/unread.

## Kiểm chứng

Vitest services/merge/components/session dùng fake API/hub, có abort stale response/retry/reconnect/read visibility. Preview-ChatUI.mjs chặn toàn bộ API/auth/hub, kiểm tra bigint/send/mute/archive/mobile/desktop. Không gọi đó là fullstack hoặc liveSignalR. Không tải thêm browser/package.
