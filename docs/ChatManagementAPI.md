# Chat REST API — 18 thao tác

Base /api, Bearer token hiện hành, role Patient hoặc Doctor và authorization owner/member trong service. Admin đơn lẻ không có quyền đọc nội dung. DTO ConversationId/MessageId/cursor/ReferenceId luôn là chuỗi thập phân; AppointmentId/UserId vẫn int.

| # | Method/path sau /api | Payload/ghi chú |
|---|---|---|
| 1 | POST /chat/conversations | { appointmentId: 50 }; 201 mới/200 có sẵn |
| 2 | GET /chat/conversations | keyword, isArchived=false, hasUnread, pageNumber=1, pageSize=20 |
| 3 | GET /chat/conversations/{id} | Card, members, Appointment status/date, watermarks, canSend |
| 4 | GET /chat/conversations/unread-count | { unreadCount } độc lập notification |
| 5 | GET /chat/appointments/{id}/eligibility | canCreate/canRead/canSend, existingConversationId, reasonCode |
| 6 | PATCH /chat/conversations/{id}/archive | 204 |
| 7 | PATCH /chat/conversations/{id}/unarchive | 204 |
| 8 | PATCH /chat/conversations/{id}/mute | 204 |
| 9 | PATCH /chat/conversations/{id}/unmute | 204 |
| 10 | GET /chat/conversations/{id}/messages | beforeId hoặc afterId, pageSize mặc định30/max100 |
| 11 | GET /chat/conversations/{id}/messages/{messageId} | DTO hiện tại, gồm tombstone |
| 12 | POST /chat/conversations/{id}/messages | clientMessageId GUID, content, replyToMessageId?; 201/200 |
| 13 | POST /chat/conversations/{id}/messages/attachments | multipart: clientMessageId, replyToMessageId?, đúng một file; 201/200 |
| 14 | PUT /chat/conversations/{id}/messages/{messageId} | content, expectedVersion hash64hex |
| 15 | DELETE /chat/conversations/{id}/messages/{messageId} | Header X-Expected-Version; 204 |
| 16 | GET /chat/conversations/{id}/messages/{messageId}/attachment | stream auth, attachment disposition, no-store, nosniff |
| 17 | PATCH /chat/conversations/{id}/read | lastReadMessageId dạng string; 204 |
| 18 | GET /chat/conversations/{id}/presence | Hai UserId/isOnline; không connection/session ID |

## Cursor

Dùng CursorPagedResult hiện có: items, nextCursor dạng string hoặc null, hasMore. Latest/before trả ID DESC; after trả ASC. Lấy Take(pageSize+1); bỏ phần dư; nextCursor là ID cuối trang nếu còn. Không offset cho message, không đồng thời before/after; cursor phải tồn tại trong cùng conversation. UI sort ASC bằng BigInt, không Number(id).

Ví dụ text:
```json
{"clientMessageId":"8110f145-a92e-49db-a148-34a992121b42","content":"Xin chào bác sĩ","replyToMessageId":null}
```

Ví dụ watermark:
```json
{"lastReadMessageId":"9007199254740993"}
```

## Lỗi và transport

400: INVALID_CHAT_ID, INVALID_CLIENT_MESSAGE_ID, MESSAGE_EMPTY, MESSAGE_TOO_LONG, INVALID_REPLY_MESSAGE, INVALID_MESSAGE_CURSOR, INVALID_READ_CURSOR, INVALID_EXPECTED_VERSION, INVALID_MESSAGE_TYPE, INVALID_CHAT_QUERY.
401: thiếu/hết hạn/session hoặc tài khoản không hợp lệ.
403: CHAT_ACCESS_DENIED hoặc role không phù hợp.
404: CONVERSATION_NOT_FOUND, MESSAGE_NOT_FOUND, ATTACHMENT_NOT_FOUND, tài nguyên ngoài scope.
409: CLIENT_MESSAGE_ID_CONFLICT, APPOINTMENT_CHAT_NOT_ALLOWED, CONVERSATION_NOT_ACTIVE, INVALID_CHAT_PARTICIPANTS, CONCURRENCY_CONFLICT, MESSAGE_ALREADY_DELETED, MESSAGE_EDIT_EXPIRED, MESSAGE_DELETE_EXPIRED; lỗi khóa/unique SQL được ánh xạ cụ thể.
413: ATTACHMENT_TOO_LARGE. 415: INVALID_ATTACHMENT_TYPE. 429: rate/concurrency limit.

Không truyền JWT ở query REST hoặc URL ảnh. File không có public URL hay physical path trong DTO. Chat REST có rate policy120 request/phút/user (IP fallback); upload dùng concurrency limiter chung2, queue0 để hạn chế buffer/decoder. Body upload tối đa10MB+64KB overhead, memory threshold lớn hơn body để không spool disk. API trả ProblemDetails theo middleware hiện có; validation binding lỗi dùng nội dung an toàn.

SignalR là /hubs/chat, không phải REST thứ19; xem ChatSignalRDesign.md. Swagger kiểm tra đủ18operations trên14paths, unauthenticated đều401.
