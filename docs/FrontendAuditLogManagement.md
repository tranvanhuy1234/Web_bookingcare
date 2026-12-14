# Giao diện Nhật ký hoạt động

Route /admin/audit-logs trong ProtectedRoute + Admin RoleRoute + AdminLayout; menu “Nhật ký hoạt động”. Lazy import AuditLogPage, không đổi thiết kế Admin portal hoặc thêm global AuditContext.

## Thành phần

- AuditLogPage/AuditSession: local selected row và session key userId+sid, tránh giữ detail của account cũ.
- useAuditLogs: server filters, page20/max100, keyword debounce400ms, revision refresh, AbortController/alive guard; reset page khi đổi filter.
- auditLogService: đúng hai GET qua apiClient hiện có, auth và AbortSignal; không fetch wrapper, write API hoặc persistent storage.
- AuditLogFilters: actorID, keyword, action constants/datalist, entity, targetID, date range, outcome, correlation, sort, page size; clear và refresh.
- AuditLogTable: thời gian Việt Nam, actor hiện tại, action/entity/ID/outcome và nút detail; không snapshot mỗi row hoặc prefetch tất cả detail.
- useAuditLogDetail/AuditLogDetailModal: request sau click, loading/error, cleanup khi đóng/đổi ID/account/unmount.
- AuditLogDiffViewer: JSON guarded, field union, added/changed/removed/unchanged label, before/after; max40fields/giới hạnvùnghiểnthị, không raw malformed JSON fallback.
- AuditLogStatus: label Thành công/Thất bại, màu chỉ bổ trợ.

OldValues/NewValues contract là JSON string hoặc null. Frontend xử lý an toàn object/string/null, primitive leaf/arrays/nestedvalue giới hạn độ sâu; invalidroot/error hiển thị “Dữ liệu nhật ký không thể hiển thị”. Không suy giá trị đã lược bỏ; nullbefore/nullafter có mô tả rõ. React text nodes, không dangerouslySetInnerHTML.

HTTPstatus null hiện “Không xác định”, không0/200 giả. Kết quả nghiệp vụ không đồng nghĩa status response. UserAgent là product/version được server nhận diện, không fingerprint và không thông tin thiết bị đã xác minh.

## Correlation và thời gian

“Xem hoạt động cùng Request” đóng modal, reset filters và áp dụng CorrelationId vào API list hiện có. Không endpoint trace riêng, không hứa distributedtrace đầy đủ. Tất cả longIDs giữ string, stable row key string, không Number(id). API civil dates xử lý full day Vietnam, frontend format Asia/Ho_Chi_Minh.

## Async và quyền

Mỗi filter/revision tạo controller mới, abort request trước; response cũ không ghi state. Hook detail không trả data ID trước khi ID đổi. RoleRoute và backend cùng kiểm tra quyền; frontend không là boundary duy nhất. Session/logout route lifecycle hủy component/request, không LocalStorage/SessionStorage cache audit.

Loading/empty/error/reload rõ ràng; table có overflow vùng riêng, filters responsive, dialog tái sử dụng common Modal hỗ trợ keyboard. Không biểu đồ/KPI/dashboard/export/edit/delete/restore.

## Kiểm chứng

AuditApi/AuditManagement tests: query false/cursors/auth/cancellation, bigint/timezone/JSON, filter/date/sort/page reset, detail lazy/modal abort/correlation, stale response, account switch và text rendering. Preview-AuditUI.mjs dùng Chromium có sẵn, intercept toàn bộ auth/API/Hub; kiểm tra mobile390/desktop1440, detail/diff/correlation, Patient403, no writes/runtime error. Đây là UI mock, không chứng minh authenticated/fullstack thật.
