# Dashboard API — giai đoạn 14

Ba endpoint GET chỉ đọc, Bearer JWT/session hiện hành và resource guard:
- GET /api/admin/dashboard — AdminOnly, toàn hệ thống.
- GET /api/doctor/dashboard — DoctorOnly, profile bác sĩ của chính caller.
- GET /api/patient/dashboard — PatientOnly, profile bệnh nhân của chính caller.

Không query doctorId/patientId/userId để chọn người khác; role scope do route/controller và service quyết định. Không endpoint POST/PUT/DELETE, không stats export.

## Query

| Tên | Quy tắc |
|---|---|
| fromDate | yyyy-MM-dd, ngày khám bắt đầu inclusive |
| toDate | yyyy-MM-dd, ngày khám kết thúc inclusive; mặc định hôm nay clinic |
| groupBy | day hoặc month, mặc địnhday, không phân biệt hoa thường |

Nếu không có fromDate: lấy29ngày trước toDate, tổng30ngày. Nếu chỉ có fromDate, toDate mặc định hôm nay. Khoảng tối đa366ngày; không clamp âm thầm.

Ví dụ:
```text
GET /api/admin/dashboard?fromDate=2026-12-01&toDate=2026-12-11&groupBy=day
GET /api/doctor/dashboard?fromDate=2026-10-01&toDate=2026-12-31&groupBy=month
```

## Response

DashboardDto:
- role, fromDate, toDate, groupBy.
- today theo clinic timezone, timeZone, generatedAtUtc.
- summary: totalAppointments, pending, confirmed, completed, cancelled, rejected, noShow, rescheduled, completionRate.
- byStatus: status numeric0..6 và count, đủ7loại.
- trend: date ISO và count; day đầy đủ ngày trống0, month date là ngày đầu bucket.
- bySpecialty: specialtyId, specialtyName hiện tại, count; tối đa10.
- upcoming: id int, appointmentCode, workDate, startTime/endTime, status, specialtyName; tối đa5.
- todayAppointments: số lịch hôm nay, mọi trạng thái.
- counts: chỉAdmin; activeUsers/activeDoctors/activePatients/activeSpecialties; Doctor/Patient null.

Không snapshot/full entity, reason, PII, chat, token hoặc phí được diễn giải thành khoản thanh toán. Appointment IDs là int như module hiện có, không thêm bigint mới.

Counts/today/upcoming là khối hiện tại không phụ thuộc date range; summary/status/trend/specialty thuộc date range. CompletionRate=Completed/Total, không lấy mẫu số các lịch đã kết thúc. Rescheduled và replacement tính từng bản ghi.

## Lỗi

- 200: response thật, dataset rỗng có count0/empty lists phù hợp.
- 400: INVALID_DASHBOARD_DATE_RANGE hoặc INVALID_DASHBOARD_GROUP; binding ngày sai dùng validation chung.
- 401: chưa đăng nhập/session/account không hợp lệ.
- 403: sai role hoặc DASHBOARD_PROFILE_REQUIRED.
- 429: rate limiter hiện có.
- 500: lỗi hệ thống qua ProblemDetails đã làm sạch.

No-store; không trả0giả khi query lỗi. Không dùng deniedGETAdmin với Audit bật như smoke chỉ đọc trên database thật. Hướng dẫn kiểm thử trong Phase14Verification.txt.
