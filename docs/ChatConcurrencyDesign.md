# Chat transaction, khóa và idempotency

Giữ nguyên19bảng/8migration. Không RowVersion ở Message, không bảng dedup, không thay index/FK. Index hiện có: unique Conversation.AppointmentId cho Appointment type; unique Message(SenderId,ClientMessageId); alternate key Message(ConversationId,Id); composite FK reply/sender membership/member lastread cùng conversation.

## Khóa

ChatWrite bắt đầu UoW transaction, Administration -> Appointment -> Conversation nếu đã tồn tại -> distinct actor/PatientUser/DoctorUser tăng dần. Khi tạo/mở từ Appointment, resolve conversation trong Appointment lock trước user locks. Khóa Conversation qua sp_getapplock Exclusive/Transaction timeout10giây. Appointment writers hiện có lấy Administration/Appointment nên phối hợp status change; không đảo thứ tự. Administration lock làm serialize rộng: an toàn dễ hiểu nhưng throughput thấp, cần load test trước tối ưu.

Sau user locks, ValidateSessionAsync(sid) rồi đọc lại state/authorization. Tạo đúng hai member; update/read/archive/mute/edit/delete/send cũng theo một thứ tự. Save lấy ID dưới khóa và giữ khóa đến commit để không có ID thấp commit muộn sau khi watermark đã vượt qua nó do Chat writers. Không preallocate message ID bên ngoài lock.

## Atomicity

Message + LastMessageAt + member unarchive + generic NewMessage notification (nếu không mute) cùng transaction. Insert/save để có ID/CreatedAt thật, cập nhật last timestamp max(old,CreatedAt), save final rồi commit. Transaction không gọi SignalR/SMTP/file decode. Chỉ sau commit phát invalidation tối thiểu; SignalR lỗi không rollback dữ liệu. Cancellation/network sau commit vẫn có thể làm client thấy failed/unknown, retry cùng GUID.

UoW giữ cơ chế abort/clear tracker/scope unusable của giai đoạn3; bổ sung RollbackConfirmed và commit-attempt evidence cho file compensation. Không retry với DbContext đã hỏng. Cụ thể hóa lỗi unique/lock/deadlock mà không trả raw SQL.

## Idempotency và version

Cùng SenderId+ClientMessageId: same conversation/type/reply và nội dung/hash-name-MIME-size attachment hiện tại -> 200existing; khác ->409. Nếu text đã sửa hoặc tin đã deleted, original payload không thể tái dựng do không thêm bảng; trả trạng thái hiện tại cùng loại/conversation/reply, không khẳng định original payload bằng nhau. Không resurrect, notify lại, đổi LastMessageAt hoặc ghi thêm. Constraint cuối cùng vẫn giữ unique.

ExpectedVersion SHA256 binary canonical gồm ID, sender, GUID, type, content, metadata attachment, reply, CreatedAt/EditedAt/IsDeleted/DeletedAt. Không đưa token này vào EF OriginalValue như RowVersion; service đọc lại và so hash dưới khóa trước sửa/thu hồi. Edit no-op không đổi timestamp; edit thật dùng timestamp monotonic, chống trùng tick. SQL writers ngoài protocol này có thể vượt qua bảo đảm; không tuyên bố tương đương database RowVersion.

Read watermark monotonic valid same conversation, tombstone hợp lệ. Unread excludesown/deleted. LastMessageAt chỉ new message, không edit/read/retry; sort activity không nhảy khi tải/đọc.

## Bằng chứng

Unit fakes chứng minh service gọi thứ tự khóa, session recheck, commit-before-event, không side effect retry, compensation policy và version/read rules. ToQueryString chứng minh EF dịch projection/filter/paging; metadata chứng minh model có key/FK hiện có, không mở SQL. **Không chứng minh rollback thực, applock/unique race, ordering, deadlock hoặc durability của SQL Server.** Các kiểm tra này cần dữ liệu thử được người dùng cho phép trên môi trường phù hợp; không tạo DBtest hay ghi BookingCareDB để hoàn tất báo cáo.
