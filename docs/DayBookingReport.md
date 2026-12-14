# Thiết kế lại luồng đặt lịch theo một ngày

Ngày bàn giao: 12/12/2026. Workspace: `D:\datlichkhambenh`.

## Kết quả và luồng sử dụng

Đã thay khu vực lịch khám công khai trên trang bác sĩ và trang tạo lịch `/booking/:doctorId` bằng bộ chọn **một ngày**. Không còn khoảng 7 ngày, nút 7 ngày trước/sau hoặc nút tải lại thường trực trong hai khu vực này.

1. Chọn bác sĩ từ danh sách hoặc trang chuyên khoa. Chuyên khoa trong bộ lọc được chuyển qua URL khi thực sự thuộc bác sĩ đó.
2. Mặc định xem hôm nay theo `Asia/Ho_Chi_Minh`; có thể kế thừa ngày hợp lệ từ liên kết đặt lịch. Chuyển ngày bằng mũi tên, input ngày, thanh 5 ngày hoặc lịch tháng. Chỉ một ngày được chọn, không tự nhảy sang ngày khác.
3. Chọn một giờ lấy từ API. Nhóm sáng/chiều/tối theo giờ bắt đầu, giữ nguyên thời gian kết thúc. Bác sĩ có một chuyên khoa hiển thị thông tin cố định; nhiều chuyên khoa dùng Select với danh sách thực tế.
4. Điền lý do khám và kiểm tra thông tin bệnh nhân lấy từ hồ sơ. Liên kết đến form hồ sơ hiện có mở tab mới; quay lại bấm “Cập nhật từ hồ sơ”. Lý do khám được giữ trong bộ nhớ của tab đặt lịch.
5. Kiểm tra thông tin và nhấn **Xác nhận đặt lịch khám**. Hai bước kiểm tra/xác nhận được gộp thành một màn hình theo lựa chọn được phép trong yêu cầu: Stepper có 3 bước và một màn hình kết quả.
6. Chỉ gửi POST sau hành động cuối, sau một GET kiểm tra lại giờ trống. Màn hình thành công đọc lại lịch hẹn từ API, hiển thị mã, bác sĩ, chuyên khoa, ngày giờ, phí đã lưu và trạng thái thực. `Pending` vẫn là **Chờ xác nhận**, chưa phải bác sĩ đã xác nhận.

Desktop dùng hai cột gần 65/35 và phần tóm tắt sticky. Mobile một cột, Stepper thu gọn, không có thanh CTA cố định che form. Khi chuyển bước, nội dung bước mới được đưa vào vùng nhìn và nhận focus; trang kết quả mở từ đầu trang.

## API và mã backend đã đối chiếu

- `backend/BookingCare.API/Controllers/PublicSchedulesController.cs`.
- `backend/BookingCare.Application/Services/Schedules/ScheduleService.cs`.
- `backend/BookingCare.Application/DTOs/Schedules/ScheduleDtos.cs`.
- `backend/BookingCare.Application/Options/ScheduleOptions.cs`, quy tắc thời gian và truy vấn repository lịch/khung giờ.
- Controller/service/DTO tạo Appointment và các service frontend đang có.

| API hiện có | Cách dùng trong giao diện mới |
| --- | --- |
| `GET /api/doctors/{id}/available-slots?date=YYYY-MM-DD` | Tải đúng một ngày khi đổi ngày/bác sĩ/chuyên khoa, thử lại lỗi, và kiểm tra ngay trước xác nhận. |
| `GET /api/doctors/{id}/available-dates?fromDate=...&toDate=...` | Chỉ gọi khi bấm “Xem ngày có lịch tiếp theo”; chia từng truy vấn tối đa 31 ngày trong giới hạn 90 ngày hiện có. Kết quả là gợi ý, người dùng phải bấm chọn ngày. |
| `GET /api/doctors/{id}` và `GET /api/patients/me` | Bác sĩ, chuyên khoa hợp lệ, giá khám và hồ sơ bệnh nhân. |
| `POST /api/patient/appointments` | Giữ payload `{ doctorId, specialtyId, timeSlotId, reason, expectedConsultationFee }`, dùng service hiện có không tự retry POST khi 401. |
| `GET /api/patient/appointments/{id}` | Đọc lại thông tin thật khi mở hoặc tải lại màn hình kết quả. |

Ngày được truyền nguyên dạng `YYYY-MM-DD`, không chuyển ngày khám qua UTC bằng `toISOString`. Phép cộng ngày/lịch tháng dùng phép tính ngày, còn “hôm nay” và thời điểm hết hạn dùng múi giờ Việt Nam. Backend vẫn quyết định cuối cùng về khả năng đặt lịch.

API giờ trống được truy vấn theo **bác sĩ/ngày**, không có tham số chuyên khoa. Đổi chuyên khoa làm xóa lựa chọn cũ và tải lại lịch của bác sĩ/ngày; không giả lập một nguồn lịch riêng theo chuyên khoa.

## State, lỗi và an toàn thao tác

- Request có `AbortController`; kết quả thuộc đúng lần truy vấn doctor/date/specialty/reload. Kết quả trả trễ bị bỏ qua kể cả khi mock transport không tuân thủ abort.
- Đổi ngày hoặc chuyên khoa xóa lựa chọn giờ ngay; quay lại ngày cũ cũng tải một snapshot mới, không đưa snapshot cũ vào màn hình trong lúc chờ.
- Loading skeleton, Empty State có biểu tượng lịch, lỗi API có “Thử lại” riêng. Lỗi kết nối không hiển thị thành ngày không có lịch.
- Khung giờ đã qua bị vô hiệu hóa; kiểm tra giờ Việt Nam được cập nhật định kỳ và kiểm tra lại tại xác nhận. Không chọn ngày đã qua hoặc vượt giới hạn 90 ngày.
- Ref khóa thao tác ngay từ preflight GET, không đợi React render nút disabled, ngăn nhấn xác nhận trùng.
- Preflight phát hiện hết giờ: không POST, đưa về chọn lịch, giữ lý do khám. Backend báo `TIME_SLOT_NOT_AVAILABLE`/`TIME_SLOT_NOT_FOUND`: bỏ lựa chọn, tải lại lịch, giữ lý do.
- Giá thay đổi: hiện giá cũ/mới và cần một lần nhấn xác nhận mới. Hồ sơ thiếu và lịch bệnh nhân trùng tiếp tục dùng lỗi nghiệp vụ hiện có.
- Preflight mất kết nối: thông báo chưa gửi yêu cầu đặt lịch. POST mất kết nối: kết quả chưa xác định, hướng dẫn kiểm tra Lịch khám của tôi; không tự POST lại.
- Không lưu thông tin bệnh nhân/lý do khám vào localStorage hoặc console. URL kế thừa chỉ tạo các identifier và ngày.
- Không sửa backend, schema, migration, API contract, auth, authorization, SignalR, trạng thái hoặc quy trình bác sĩ xác nhận trong nhiệm vụ này.

## File tạo mới

Trong `frontend/src/components/appointment/`:

- `BookingDatePicker.jsx`: input ngày, điều hướng, thanh ngày nhanh, lịch tháng, keyboard/Escape.
- `BookingSchedulePicker.jsx`: tổng hợp lịch, skeleton, empty/error và tìm ngày tiếp theo.
- `BookingTimeSlots.jsx`: radio grid một lựa chọn, nhóm buổi và giờ đã qua.
- `SpecialtySelector.jsx`: chuyên khoa cố định hoặc Select thực tế.
- `BookingSummary.jsx`: bác sĩ/ảnh, ngày, giờ, chuyên khoa, giá và hành động.
- `PatientInformation.jsx`: thông tin hồ sơ dùng lại ở bước kiểm tra.

`BookingStepper.jsx` được hoàn thiện trong nhóm component này; file vốn đang là untracked trong workspace từ đợt giao diện trước, không phải thay đổi nghiệp vụ backend.

Các file mới khác:

- `frontend/src/hooks/useDayAvailability.js`, `useNextBookingDate.js`.
- `frontend/src/utils/bookingDateUtils.js`.
- `frontend/src/styles/day-booking.css`.
- `frontend/src/test/DayBooking.test.jsx`: 16 case bổ sung.
- `scripts/Preview-DayBookingUI.mjs` và báo cáo này.

## File hiện có đã chỉnh trong nhiệm vụ này

- `frontend/src/hooks/useBooking.js`.
- `frontend/src/components/appointment/BookingForm.jsx`, `AppointmentDetail.jsx`.
- `frontend/src/components/schedule/DoctorAvailability.jsx`.
- `frontend/src/components/doctor/DoctorCard.jsx`, `DoctorList.jsx`, `DoctorSection.jsx`.
- `frontend/src/pages/public/DoctorsPage.jsx`.
- `frontend/src/pages/patient/BookingPage.jsx`, `BookingSuccessPage.jsx`.
- `frontend/src/routes/AppRoutes.jsx`: lazy-load hai trang booking, giữ guards hiện có.
- `frontend/src/main.jsx`: import CSS đặt lịch.
- `frontend/src/test/AppointmentManagement.test.jsx`, `ScheduleManagement.test.jsx`: cập nhật tương tác/nhãn mới, giữ kiểm tra payload, lỗi nghiệp vụ và chống gửi trùng.
- `scripts/Preview-AppointmentUI.mjs`: cập nhật luồng chọn ngày/giờ/CTA, token mô phỏng có hạn dùng và chặn Hub.

Workspace đã có nhiều thay đổi giai đoạn 13/14 và Premium UI từ trước. Danh sách `git status` toàn dự án không đồng nghĩa toàn bộ đều được sửa trong nhiệm vụ này.

## Kết quả kiểm tra cuối

Đã đọc `docs/TestingGuide.md` trước khi chạy kiểm tra. Không cài thêm package hoặc browser.

| Kiểm tra | Kết quả |
| --- | --- |
| `npm.cmd run build` | PASS. Vite 324 modules; entry JS 489.80 kB, gzip 141.08 kB; CSS 88.14 kB. |
| `npm.cmd run lint` | PASS, không có lỗi/cảnh báo. |
| `npm.cmd test` | **255/255 PASS, 30 files**; gồm 16 case một ngày mới và các kiểm tra hồi quy cũ. |
| `node scripts/Preview-DayBookingUI.mjs` | **84 kiểm tra PASS, 41 ảnh**, 0 runtime errors. Tất cả API/auth/Hub được mock; 3 POST mô phỏng ở RAM gồm conflict, mất mạng và thành công. |
| `node scripts/Preview-AppointmentUI.mjs` | PASS: guest đăng nhập mô phỏng trở lại booking, 3 bước và kết quả, 1 mocked create, danh sách bệnh nhân, modal từ chối bác sĩ, danh sách admin; mobile không tràn ngang, 0 runtime errors. |
| `GET http://localhost:5173` | 200, Vite đang chạy. |
| Public GET available-slots của bác sĩ 1 ngày hiện tại | Thành công, 0 slot; chỉ đọc. Không dùng kết quả này để kết luận bác sĩ nghỉ hoặc đã hết chỗ. |
| Backend build/unit | Không chạy lại: nhiệm vụ này không sửa backend. Kết quả lịch sử không tính là kiểm chứng mới. |
| SQL integration/E2E launcher thật | **Không chạy**; giữ nguyên guard. Không tạo DB test, không migration/reset/seed, không tạo lịch hẹn thật. |

Responsive đã chụp ở **360, 390, 430, 768, 1024, 1440, 1920px**, gồm chọn lịch, popup lịch tháng, hồ sơ, xác nhận và kết quả. Script kiểm tra không tràn ngang toàn trang, popup trong viewport, Escape, đổi ngày bằng lịch, kết quả API trả trễ, đổi chuyên khoa, empty/tìm ngày tiếp theo, lỗi/retry, hết giờ ở preflight, conflict POST, mất mạng và xác nhận trùng.

## Ảnh và bằng chứng

- Trước sửa: [mobile](screenshots/premium/day-booking-before/patient-booking-1-390.jpg), [desktop](screenshots/premium/day-booking-before/patient-booking-1-1440.jpg).
- Sau sửa: [desktop chọn lịch](screenshots/day-booking/booking-select-1440.jpg), [mobile chọn lịch](screenshots/day-booking/booking-select-390.jpg).
- [Lịch tháng mobile](screenshots/day-booking/calendar-390.jpg), [thông tin bệnh nhân](screenshots/day-booking/patient-info-390.jpg), [xác nhận](screenshots/day-booking/confirmation-1440.jpg).
- [Kết quả](screenshots/day-booking/success-1440.jpg), [empty](screenshots/day-booking/public-empty-390.jpg), [lỗi API](screenshots/day-booking/public-api-error-1440.jpg), [hết giờ khi xác nhận](screenshots/day-booking/booking-slot-lost-1440.jpg).
- [Chi tiết 84 kiểm tra và request mô phỏng](screenshots/day-booking/results.json).

Các ảnh là preview có dữ liệu mô phỏng được ghi rõ “Minh họa”, không phải bằng chứng đặt lịch thật. Ảnh bác sĩ dùng URL avatar hiện có; fallback trung tính khi thiếu ảnh. Biểu tượng lịch/thành công dùng SVG trong hệ thống Icon của dự án, không cần tải/hotlink ảnh mới. Trải nghiệm tham khảo: [quy trình Medpro](https://medpro.vn/quy-trinh); không bổ sung thanh toán hoặc đặt hộ khi API chưa hỗ trợ.

## Giới hạn còn lại

1. `AvailableTimeSlotDto` chỉ có `TimeSlotId`, `StartTime`, `EndTime` và chỉ trả giờ khả dụng. Không có dữ liệu để phân biệt không có lịch làm việc, đã hết chỗ, khóa giờ, hoặc sức chứa. UI không vẽ các trạng thái giả. Giờ đã trả về nhưng vừa trôi qua có thể được đánh dấu hết hạn ở client.
2. DTO công khai hiện không có cơ sở y tế/địa chỉ khám hoặc thông tin đặt hộ. Những thông tin này không được bịa hoặc hardcode vào phần tóm tắt/kết quả.
3. Modal **đổi lịch hẹn cũ** và lịch quản trị/bác sĩ được giữ nguyên. Đợt này thay luồng tạo lịch của bệnh nhân và lịch công khai, không thay nghiệp vụ đổi lịch hoặc lịch làm việc của bác sĩ.
4. Mock/unit/browser preview không chứng minh SQL constraint, transaction, concurrency nhiều bệnh nhân, SMTP hoặc SignalR thật. Chưa chạy POST có xác thực lên dữ liệu chính; cần dữ liệu được phép trước khi kiểm chứng fullstack có ghi.
5. Nếu giảm `ScheduleOptions.MaxScheduleDaysAhead` xuống thấp hơn cấu hình 90 ngày hiện tại, backend vẫn từ chối ngày không hợp lệ; frontend chưa có endpoint cấu hình công khai để tự biết giới hạn mới.

Xem giao diện đang chạy tại `http://localhost:5173/doctors/1` hoặc đăng nhập tài khoản Patient hiện có rồi mở `/booking/1`. Ngày không có lịch thật sẽ hiện Empty State theo dữ liệu API, không tự thêm lịch làm việc.
