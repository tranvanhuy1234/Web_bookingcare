# Review API —20endpoint mới

Patient/Doctor cần JWT/session và role tương ứng; Admin dùng AdminOnly. Service kiểm tra lại current role/profile/ownership. Private response NoStore. Public không cần JWT nhưng Doctor phải đủ PublicEligible. AdminReviewDto có cấu trúc {review:ReviewDto,patientId,patientName,moderatedByUserId,canModerate}; Doctor/Public dùng DTO riêng tối thiểu.

## Endpoint

| # | Method/URL | Response thành công |
|---|---|---|
|1|GET /api/patient/appointments/{id}/review-eligibility|200 ReviewEligibilityDto|
|2|POST /api/patient/reviews|201 ReviewDto mới;200 nếu restore|
|3|GET /api/patient/reviews|200 PagedResult<ReviewDto>|
|4|GET /api/patient/reviews/{id}|200 ReviewDto|
|5|PUT /api/patient/reviews/{id}|200 ReviewDto|
|6|DELETE /api/patient/reviews/{id}|204|
|7|GET /api/doctor/reviews|200 PagedResult<DoctorReviewDto>|
|8|GET /api/doctor/reviews/{id}|200 DoctorReviewDto|
|9|GET /api/doctor/reviews/summary|200 DoctorRatingSummaryDto|
|10|POST /api/doctor/reviews/{id}/reply|201 DoctorReviewDto|
|11|PUT /api/doctor/reviews/{id}/reply|200 DoctorReviewDto|
|12|DELETE /api/doctor/reviews/{id}/reply|204|
|13|GET /api/admin/reviews|200 PagedResult<AdminReviewDto>|
|14|GET /api/admin/reviews/{id}|200 AdminReviewDto|
|15|PATCH /api/admin/reviews/{id}/approve|200 AdminReviewDto|
|16|PATCH /api/admin/reviews/{id}/reject|200 AdminReviewDto|
|17|PATCH /api/admin/reviews/{id}/hide|200 AdminReviewDto|
|18|PATCH /api/admin/reviews/{id}/publish|200 AdminReviewDto|
|19|GET /api/doctors/{doctorId}/reviews|200 PagedResult<PublicReviewDto>|
|20|GET /api/doctors/{doctorId}/rating-summary|200 DoctorRatingSummaryDto|

id/doctorId int dương; route int tránh xung đột summary. Không AdminDELETE, resubmit/restore endpoint riêng hoặc API sửa rating tùy ý. POST restore tuần tự theo Appointment: request cạnh tranh sau restore nhận REVIEW_ALREADY_EXISTS thay vì tạo bản thứ hai.

## Request

Ví dụ minh họa, không seed dữ liệu:

```json
{"appointmentId":50,"rating":4,"comment":"Nội dung nhận xét"}
```

Rating int1..5, comment nullable/tối đa2000, whitespace->null; trim biên không đổi ý nghĩa. PatientId/DoctorId/status/decision/reply/timestamps không có trong write DTO, không mass assign entity.

PUT Patient:

```json
{"rating":3,"comment":"Nội dung mới","expectedVersion":"<64 ký tự hex từ GET>"}
```

Approve/Publish: {expectedVersion}; Reject/Hide: {reason,expectedVersion}, reason bắt buộc/tối đa500; Reply POST/PUT: {reply,expectedVersion}, reply bắt buộc/tối đa2000.

Hai DELETE không body; header X-Expected-Version lấy nguyên từ GET. Header không phải auth, vẫn cần Bearer. Version sai định dạng400; stale409; không retry tự động với version mới. Nếu request trước không rõ thành công hay thất bại, đọc lại thay vì tự replay.

## Query

Chung: pageNumber>=1, pageSize mặc định10/tối đa100, rating1..5, sortBy CreatedAt/Rating/UpdatedAt/ModeratedAt (whitelist), sortDirection ASC/DESC. Cùng giá trị dùng Id tie-break. Ngày tạo fromDate/toDate yyyy-MM-dd tại timezone phòng khám, chuyển UTC khoảng [from,to+1). Biên tràn/đảo ngày trả400.

Patient: moderationStatus0..3, rating/date/sort/page; không mặc định deleted. Doctor: rating/hasReply/date/sort/page; moderationStatus không mở quyền, luôn Published/chưa xóa. Admin: keyword<=200, doctorId/patientId, moderationStatus, rating, isDeleted (mặc địnhfalse), date/sort/page; keyword tìm tên/mã lịch/reviewId, không tìm lý do khám. Public: rating/sort/page, không nhận quyền moderation/ownership từ query; UI dùng CreatedAt hoặc Rating. Ngày hiển thị là CreatedAt, không gọi là PublishedAt.

Public DTO:

```json
{"id":100,"rating":4,"comment":"Nội dung nhận xét","reviewerDisplayName":"Bệnh nhân ẩn danh","doctorReply":null,"repliedAt":null,"createdAt":"2026-12-10T01:00:00Z","isVerifiedReview":true}
```

Không Patient/UserId/avatar/name đầy đủ/AppointmentId/code/reason/moderation/version. Doctor DTO cũng ẩn danh và không nhận dữ liệu bệnh nhân đầy đủ; có expectedVersion và canReply. ReviewDto Patient có doctor/appointment/rating/comment/reply/status/reason/times/expectedVersion/canEdit/canDelete/canRestore. CanAction chỉ UI hint.

Rating summary:

```json
{"doctorId":21,"averageRating":null,"totalReviews":0,"fiveStarCount":0,"fourStarCount":0,"threeStarCount":0,"twoStarCount":0,"oneStarCount":0}
```

## Status/error

401 chưa auth/session invalid;403 sai role/profile ghi không hoạt động hoặc MODERATION_CONFLICT_OF_INTEREST.404 REVIEW_NOT_FOUND/APPOINTMENT_NOT_FOUND/DOCTOR_NOT_FOUND/REPLY_NOT_FOUND. Doctor đọc/reply Review chưa public/deleted/ngoài phạm vi trả404 để không lộ dữ liệu.400 INVALID_RATING/INVALID_EXPECTED_VERSION/COMMENT_TOO_LONG/REPLY_REQUIRED/MODERATION_REASON_REQUIRED/REVIEW_TEXT_TOO_LONG/INVALID_REVIEW_QUERY/INVALID_REVIEW_ID và lỗi binding.

409 APPOINTMENT_NOT_COMPLETED/REVIEW_ALREADY_EXISTS/REVIEW_DELETED/REVIEW_HIDDEN/INVALID_MODERATION_TRANSITION/REPLY_ALREADY_EXISTS/CONCURRENCY_CONFLICT/RESOURCE_BUSY/NOTIFICATION_DUPLICATE. Unknown exception500 generic ProblemDetails, không lộ SQL constraint/stack/secret. Không chuyển mọi lỗi persistence thành duplicate.

Swagger có20route mới, typed response Review/Doctor DTO; Doctor API cũ được bổ sung response metadata cho rating fields. Smoke chưa JWT:18private401,2public404 với ID không tồn tại. Chưa chạy write bằng tài khoản thật.
