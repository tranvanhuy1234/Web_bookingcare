# API Schedule Management — 26 endpoint

DateOnly: yyyy-MM-dd. TimeOnly request: HH:mm:ss, ví dụ 08:00:00; không phần giây. Clinic timezone Asia/Ho_Chi_Minh, audit UTC. RowVersion response/request: Base64 của 8 byte. Không nhận Entity hoặc thay DoctorId/WorkDate sau tạo.

## DoctorOnly + ownership

| Method | URL | Request | Response | HTTP |
|---|---|---|---|---|
| GET | /api/doctor/schedules | ScheduleListQuery / AdminScheduleListQuery | PagedResult<ScheduleDto> | 200 |
| GET | /api/doctor/schedules/{id} | route id | ScheduleDetailDto | 200 |
| POST | /api/doctor/schedules | CreateScheduleRequest / AdminCreateScheduleRequest | ScheduleDetailDto + Location | 201 |
| POST | /api/doctor/schedules/batch | CreateBatchSchedulesRequest / AdminCreateBatchSchedulesRequest | BatchScheduleResultDto | 201 |
| PUT | /api/doctor/schedules/{id} | UpdateScheduleRequest | ScheduleDetailDto | 200 |
| PATCH | /api/doctor/schedules/{id}/status | UpdateScheduleStatusRequest | ScheduleDetailDto | 200 |
| POST | /api/doctor/schedules/{id}/slots | AddTimeSlotsRequest | ScheduleDetailDto | 201 |
| DELETE | /api/doctor/schedules/{id}/slots/{slotId} | query rowVersion (Base64, URL encode) | Không body | 204 |
| PATCH | /api/doctor/schedules/{id}/slots/{slotId}/block | BlockTimeSlotRequest | ScheduleDetailDto | 200 |
| PATCH | /api/doctor/schedules/{id}/slots/{slotId}/unblock | UnblockTimeSlotRequest | ScheduleDetailDto | 200 |
| PATCH | /api/doctor/schedules/{id}/slots/batch-block | BatchBlockTimeSlotsRequest | ScheduleDetailDto | 200 |
| PATCH | /api/doctor/schedules/{id}/slots/batch-unblock | BatchUnblockTimeSlotsRequest | ScheduleDetailDto | 200 |

## AdminOnly

| Method | URL | Request | Response | HTTP |
|---|---|---|---|---|
| GET | /api/admin/schedules | ScheduleListQuery / AdminScheduleListQuery | PagedResult<ScheduleDto> | 200 |
| GET | /api/admin/schedules/{id} | route id | ScheduleDetailDto | 200 |
| POST | /api/admin/schedules | CreateScheduleRequest / AdminCreateScheduleRequest | ScheduleDetailDto + Location | 201 |
| POST | /api/admin/schedules/batch | CreateBatchSchedulesRequest / AdminCreateBatchSchedulesRequest | BatchScheduleResultDto | 201 |
| PUT | /api/admin/schedules/{id} | UpdateScheduleRequest | ScheduleDetailDto | 200 |
| PATCH | /api/admin/schedules/{id}/status | UpdateScheduleStatusRequest | ScheduleDetailDto | 200 |
| POST | /api/admin/schedules/{id}/slots | AddTimeSlotsRequest | ScheduleDetailDto | 201 |
| DELETE | /api/admin/schedules/{id}/slots/{slotId} | query rowVersion (Base64, URL encode) | Không body | 204 |
| PATCH | /api/admin/schedules/{id}/slots/{slotId}/block | BlockTimeSlotRequest | ScheduleDetailDto | 200 |
| PATCH | /api/admin/schedules/{id}/slots/{slotId}/unblock | UnblockTimeSlotRequest | ScheduleDetailDto | 200 |
| PATCH | /api/admin/schedules/{id}/slots/batch-block | BatchBlockTimeSlotsRequest | ScheduleDetailDto | 200 |
| PATCH | /api/admin/schedules/{id}/slots/batch-unblock | BatchUnblockTimeSlotsRequest | ScheduleDetailDto | 200 |

## Public

| Method | URL | Query | Response |
|---|---|---|---|
| GET | /api/doctors/{doctorId}/available-dates | fromDate,toDate optional; mặc định hôm nay + 6 ngày, giới hạn theo horizon cấu hình | AvailableDateDto[] |
| GET | /api/doctors/{doctorId}/available-slots | date bắt buộc | AvailableTimeSlotDto[] |

Chỉ hai action này AllowAnonymous. Route IDs có constraint int. Doctor không tồn tại/không đủ điều kiện:404; Doctor hợp lệ không có availability:200 []. Query public trong hôm nay..90 ngày tới, khoảng dates tối đa31ngày, không trả quá khứ. Public không có Note, BlockReason, RowVersion, thông tin bệnh nhân hoặc Appointment.

## Query quản lý

FromDate/ToDate optional, mặc định hôm nay-30..hôm nay+31; khoảng tối đa366 ngày để xem lịch sử. IsActive nullable. SortBy WorkDate/CreatedAt/DoctorName; SortDirection ASC/DESC; mặc định WorkDate ASC, tie-break Id. PageNumber>=1, PageSize1..100 mặc định10; từ chối offset vượt int.

Admin thêm Keyword (tên Doctor, tối đa200), DoctorId, SpecialtyId (link/chuyên khoa active chưa deleted). Doctor không có DoctorId trong HTTP query model; service luôn lấy Doctor qua current User, không dùng ID từ client. Truy vấn lọc/đếm/sắp xếp/phân trang ở SQL. UI Calendar tải mọi page để không bỏ sót ngày.

## Payload

Tạo một ngày Doctor:
```json
{"workDate":"2026-12-15","timeRanges":[{"startTime":"08:00:00","endTime":"11:30:00"},{"startTime":"13:30:00","endTime":"17:00:00"}],"note":"Hai ca làm việc"}
```
Admin thêm doctorId ở root. Tạo 14 TimeSlot, không tạo giờ nghỉ. WorkDate là ngày phòng khám, không phải UTC datetime. Ngày ví dụ phải được điều chỉnh theo ngày thực khi dùng.

Batch:
```json
{"fromDate":"2026-12-14","toDate":"2026-12-20","daysOfWeek":[1,3,5],"timeRanges":[{"startTime":"08:00:00","endTime":"11:30:00"}],"note":null}
```
DaysOfWeek dùng enum số .NET:0 Chủ nhật,1 Thứ hai,...6 Thứ bảy. Khoảng tối đa31 ngày tính cả2 đầu, không rỗng/không trùng thứ, phải chọn được ngày. Một request/một commit; bất kỳ ngày trùng/giờ qua đều từ chối toàn bộ. Response có createdScheduleCount,createdTimeSlotCount,dates. Các ngày trùng tìm thấy được liệt kê trong ProblemDetails.detail; không tự bỏ qua hoặc gửi lại.

Cập nhật note: {"note":"Ghi chú mới","rowVersion":"AAAAAAAAAAE="}. Chỉ sửa note, cho phép sửa ghi chú lịch sử, không sửa ngày/giờ/Doctor. Status: {"isActive":false,"rowVersion":"AAAAAAAAAAE="}.

Thêm giờ: {"timeRanges":[{"startTime":"18:00:00","endTime":"19:00:00"}],"scheduleRowVersion":"AAAAAAAAAAE="}. Từ chối toàn bộ khi có giờ trùng, lịch inactive hoặc đã bắt đầu. Parent được force UPDATE để thay RowVersion khi thay collection.

Block: {"blockReason":"Nghỉ đột xuất","rowVersion":"AAAAAAAAAAE="}. Unblock: {"rowVersion":"AAAAAAAAAAE="}. Single và batch đều conflict nếu trạng thái đã đúng yêu cầu; không ghi đè lý do từ phiên bản cũ.

Batch block: {"slots":[{"slotId":1,"rowVersion":"AAAAAAAAAAE="}],"blockReason":"Nghỉ đột xuất"}. Batch unblock chỉ slots.1..32 ID khác nhau cùng schedule, kiểm tra tất cả trước sửa; một phiên bản cũ/occupied/expired/khác lịch làm thất bại cả request.

DELETE dùng query nhất quán: /api/doctor/schedules/1/slots/2?rowVersion=AAAAAAAAAAE%3D. URLSearchParams ở frontend encode cả dấu + / =. Không xóa Schedule, không xóa slot đã từng có bất kỳ Appointment nào, kể cả đã Cancelled/Rejected/Rescheduled.

## Response

ScheduleDto: id,doctorId,doctorName,workDate,isActive,totalSlots,availableSlots,bookedSlots,blockedSlots,expiredSlots,rowVersion.

ScheduleDetailDto có cấu trúc **summary:ScheduleDto**, note,createdAt,updatedAt,timeSlots[]. TimeSlotDto: id,doctorScheduleId,startTime,endTime,isBlocked,blockReason,isBooked,isExpired,status,rowVersion. Không có dữ liệu Appointment/Patient.

Ví dụ response rút gọn:
```json
{"summary":{"id":1,"doctorId":10,"doctorName":"Bác sĩ A","workDate":"2026-12-15","isActive":true,"totalSlots":1,"availableSlots":1,"bookedSlots":0,"blockedSlots":0,"expiredSlots":0,"rowVersion":"AAAAAAAAAAE="},"note":null,"createdAt":"2026-12-09T10:00:00Z","updatedAt":null,"timeSlots":[{"id":2,"doctorScheduleId":1,"startTime":"08:00:00","endTime":"08:30:00","isBlocked":false,"blockReason":null,"isBooked":false,"isExpired":false,"status":"Available","rowVersion":"AAAAAAAAAAE="}]}
```
AvailableDateDto:{workDate,availableSlotCount}. AvailableTimeSlotDto:{timeSlotId,startTime,endTime}. Availability chỉ là ảnh chụp lúc đọc, không giữ chỗ hoặc tạo Appointment.

## Lỗi

Dùng ProblemDetails hiện có, errorCode và traceId; không raw SQL/stack trace.

- 400: INVALID_WORK_DATE,INVALID_TIME_RANGE,INVALID_BATCH_DATE_RANGE,TIME_RANGE_OVERLAP,INVALID_ROW_VERSION, hoặc Validation cho note/reason/query/IDs sai.
- 401/403: phiên hoặc role không hợp lệ, không bắt xác minh email.
- 404: SCHEDULE_NOT_FOUND,TIME_SLOT_NOT_FOUND,DOCTOR_NOT_FOUND. Doctor yêu cầu lịch người khác trả404.
- 409: SCHEDULE_ALREADY_EXISTS,TIME_SLOT_ALREADY_EXISTS,SCHEDULE_OR_SLOT_ALREADY_EXISTS (unique SQL fallback),CONCURRENCY_CONFLICT,SCHEDULE_INACTIVE,SCHEDULE_HAS_PENDING_APPOINTMENTS,SCHEDULE_NO_FUTURE_SLOTS,DOCTOR_NOT_ELIGIBLE,TIME_SLOT_OCCUPIED,TIME_SLOT_EXPIRED,TIME_SLOT_HAS_HISTORY,TIME_SLOT_BLOCKED,TIME_SLOT_ALREADY_UNBLOCKED.
- 429/500: theo middleware/rate limiting hiện có, không đổi mọi exception thành400.

Cập nhật thành công trả snapshot và phiên bản mới; DELETE204 thì client tải lại detail. 409 chỉ hiển thị lỗi và nút tải lại, không tự retry ghi.
