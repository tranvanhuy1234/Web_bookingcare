# Appointment Management API — 23 endpoint

Tất cả endpoint yêu cầu phiên hợp lệ và policy PatientOnly/DoctorOnly/AdminOnly tương ứng. Actor do controller gán cố định, không nhận từ client. PatientId/DoctorId dùng cho ownership luôn được resolve từ UserId hiện tại. User nhiều role vẫn chịu quyền của endpoint đang dùng. Không xác minh email bắt buộc.

## patient

| Method | URL | Request / query | Response |
|---|---|---|---|
| POST | /api/patient/appointments | CreateAppointmentRequest | 201 AppointmentDto + Location |
| GET | /api/patient/appointments | AppointmentListQuery | 200 PagedResult<AppointmentDto> |
| GET | /api/patient/appointments/{id} | — | 200 AppointmentDto |
| PATCH | /api/patient/appointments/{id}/cancel | CancelAppointmentRequest | 200 AppointmentDto |
| POST | /api/patient/appointments/{id}/reschedule | RescheduleAppointmentRequest | 201 AppointmentRescheduleResultDto |
| GET | /api/patient/appointments/{id}/history | pageNumber/pageSize | 200 PagedResult<AppointmentHistoryDto> |

## doctor

| Method | URL | Request / query | Response |
|---|---|---|---|
| GET | /api/doctor/appointments | DoctorAppointmentListQuery / AdminAppointmentListQuery | 200 PagedResult<AppointmentDto> |
| GET | /api/doctor/appointments/{id} | — | 200 AppointmentDto |
| PATCH | /api/doctor/appointments/{id}/confirm | AppointmentVersionRequest | 200 AppointmentDto |
| PATCH | /api/doctor/appointments/{id}/reject | RejectAppointmentRequest | 200 AppointmentDto |
| PATCH | /api/doctor/appointments/{id}/cancel | CancelAppointmentRequest | 200 AppointmentDto |
| PATCH | /api/doctor/appointments/{id}/complete | AppointmentVersionRequest | 200 AppointmentDto |
| PATCH | /api/doctor/appointments/{id}/no-show | AppointmentVersionRequest | 200 AppointmentDto |
| GET | /api/doctor/appointments/{id}/history | pageNumber/pageSize | 200 PagedResult<AppointmentHistoryDto> |

## admin

| Method | URL | Request / query | Response |
|---|---|---|---|
| GET | /api/admin/appointments | DoctorAppointmentListQuery / AdminAppointmentListQuery | 200 PagedResult<AppointmentDto> |
| GET | /api/admin/appointments/{id} | — | 200 AppointmentDto |
| PATCH | /api/admin/appointments/{id}/confirm | AppointmentVersionRequest | 200 AppointmentDto |
| PATCH | /api/admin/appointments/{id}/reject | RejectAppointmentRequest | 200 AppointmentDto |
| PATCH | /api/admin/appointments/{id}/cancel | CancelAppointmentRequest | 200 AppointmentDto |
| PATCH | /api/admin/appointments/{id}/complete | AppointmentVersionRequest | 200 AppointmentDto |
| PATCH | /api/admin/appointments/{id}/no-show | AppointmentVersionRequest | 200 AppointmentDto |
| POST | /api/admin/appointments/{id}/reschedule | RescheduleAppointmentRequest | 201 AppointmentRescheduleResultDto |
| GET | /api/admin/appointments/{id}/history | pageNumber/pageSize | 200 PagedResult<AppointmentHistoryDto> |

Các ID có route constraint int. Không có API Appointment công khai, DELETE, Admin tạo hộ, sửa status tùy ý, sửa/xóa history hoặc Doctor đổi lịch. ResponseCache NoStore/None áp dụng cả ba controller.

## Request

Tạo lịch Patient:
```json
{"doctorId":20,"specialtyId":1,"timeSlotId":41,"reason":"Lý do khám tùy chọn","expectedConsultationFee":200000}
```
DoctorId/SpecialtyId/TimeSlotId phải dương. Reason optional<=1000. ExpectedConsultationFee là trường JSON bắt buộc, kể cả khi giá bằng0; decimal không âm, tối đa decimal(18,2), không quá2 chữ số thập phân. Không nhận PatientId, Code, Status, fee chính thức hoặc audit fields. Slot/ngày/giờ được truy vấn lại từ database, không từ client.

Confirm/complete/no-show:
```json
{"rowVersion":"AAAAAAAAAAE="}
```
Reject: {"reason":"Không thể tiếp nhận","rowVersion":"AAAAAAAAAAE="}. Reason bắt buộc, tối đa500. Cancel: {"cancellationReason":"Thay đổi kế hoạch","rowVersion":"AAAAAAAAAAE="}, bắt buộc<=500.

Reschedule:
```json
{"newTimeSlotId":42,"reason":"Đổi giờ khám","expectedConsultationFee":250000,"rowVersion":"AAAAAAAAAAE="}
```
Reason bắt buộc<=1000, expected fee bắt buộc, slot mới khác slot cũ/cùng Doctor, giữ Patient/Specialty. Chỉ Confirmed, Patient trước giờ khám ít nhất2giờ (config hiện hành), Admin trước giờ bắt đầu. Old→Rescheduled + New→Pending trong một transaction. Không sửa slot/code/fee/reason cũ; reason đổi lịch nằm trong history, reason khám cũ được sao chép sang lịch mới.

RowVersion Base64 của8byte, bắt buộc với mọi mutation sau tạo; thiếu/sai400, cũ409. Không tự retry bằng token mới. Mọi reason chỉ là plain text.

## Query

Patient: status,fromDate,toDate,upcoming,history,sortBy,sortDirection,pageNumber,pageSize. Doctor thêm keyword theo PatientName/Code (chỉ trong lịch sở hữu). Admin thêm keyword (Code/PatientName/DoctorName),doctorId,patientId,specialtyId,minFee,maxFee.

Status enum0Pending,1Confirmed,2Completed,3Cancelled,4Rejected,5NoShow,6Rescheduled. Từ chối giá trị ngoài enum. From/To là WorkDate phòng khám, không CreatedAt; from<=to. MinFee/MaxFee không âm, hợp decimal(18,2), max>=min. Keyword<=200.

Upcoming: Pending/Confirmed và chưa bắt đầu. History: trạng thái kết thúc hoặc đã đến giờ bắt đầu. Không bật cả hai; không tự đổi status của lịch quá giờ. SortBy AppointmentDate/CreatedAt/ConsultationFee, direction ASC/DESC. Mặc định AppointmentDate DESC, WorkDate+StartTime+Id ổn định; các sort khác tie-break Id. PageNumber>=1, size1..100 mặc định10, kiểm tra overflow offset. Lọc/sort/page/projection tại SQL.

## Response và quyền riêng tư

AppointmentDto phẳng: id,appointmentCode,doctorId,doctorName,doctorAvatarUrl,specialtyId,specialtyName,timeSlotId,workDate,startTime,endTime,status,consultationFee,reason,cancellationReason,createdAt,updatedAt,confirmedAt,cancelledAt,completedAt,rescheduledFromId,rescheduledToId,rowVersion và các cờ canCancel/canReschedule/canConfirm/canReject/canComplete/canMarkNoShow.

List không tải reason và cancellationReason. Doctor/Admin có patient:{id,name}; detail thêm phoneNumber,dateOfBirth,gender. Patient endpoint không có object patient. Không trả User/Patient Entity, email, hash/token hoặc dữ liệu Patient khác. Các cờ action chỉ gợi ý UI, service luôn kiểm tra lại.

AppointmentHistoryDto: id,oldStatus nullable,newStatus,changedAt,changedBy,note; phân trang tăng dần ChangedAt+Id. Admin hiện có được gắn nhãn “Quản trị viên”, người thực hiện khác hiển thị tên phù hợp; đây là thông tin liên quan hiện tại, không snapshot danh tính lịch sử. Relationship old/new chỉ là ID, endpoint đích vẫn kiểm tra ownership.

AppointmentRescheduleResultDto:{oldAppointment:AppointmentDto,newAppointment:AppointmentDto}. ConsultationFee luôn là fee đã lưu trên từng Appointment. Tên/ảnh lấy từ dữ liệu liên quan hiện tại, không phải snapshot lịch sử. DateOnly yyyy-MM-dd, TimeOnly HH:mm:ss; thời gian khám tại Việt Nam, audit timestamp mang nghĩa UTC.

## Business errors và ProblemDetails

400: Validation (ID/reason/fee/query sai), INVALID_ROW_VERSION. Sai format JSON/date/decimal được model binding trả400.
401: chưa đăng nhập/phiên không hợp lệ.403: role không phù hợp.404: APPOINTMENT_NOT_FOUND, TIME_SLOT_NOT_FOUND; lịch người khác trả404.

409:
- PATIENT_NOT_ELIGIBLE; PATIENT_PROFILE_INCOMPLETE kèm missingFields.
- DOCTOR_NOT_ELIGIBLE; SPECIALTY_NOT_AVAILABLE; TIME_SLOT_NOT_AVAILABLE; PATIENT_APPOINTMENT_OVERLAP.
- CONSULTATION_FEE_CHANGED kèm currentConsultationFee; không tạo lịch và không tự gửi lại.
- INVALID_APPOINTMENT_TRANSITION; APPOINTMENT_ALREADY_STARTED; APPOINTMENT_NOT_ENDED.
- CANCELLATION_DEADLINE_PASSED; RESCHEDULE_DEADLINE_PASSED.
- CONCURRENCY_CONFLICT; APPOINTMENT_CODE_CONFLICT; APPOINTMENT_ALREADY_RESCHEDULED; APPOINTMENT_REFERENCE_CONFLICT; RESOURCE_BUSY.

Code conflict được Infrastructure phân biệt đúng index AppointmentCode/TimeSlotId/RescheduledFromId; không gán mọi lỗi persistence thành lỗi slot. Deadlock/lock timeout trả RESOURCE_BUSY khi xác định được, không retry tự động. Lỗi không nhận diện500 theo middleware cũ, có traceId; không trả SQL/constraint name/stack trace hoặc reason trong log.

Ví dụ fee conflict:
```json
{"status":409,"title":"CONSULTATION_FEE_CHANGED","detail":"Giá khám đã thay đổi. Vui lòng xác nhận lại.","errorCode":"CONSULTATION_FEE_CHANGED","currentConsultationFee":250000,"traceId":"..."}
```
Đúng mốc còn2giờ Patient được hủy/đổi; đúng StartTime đã bắt đầu, đúng EndTime được complete/no-show. Deadline dùng AppointmentOptions và cùng ScheduleClock/clinic timezone, không theo múi giờ trình duyệt.
