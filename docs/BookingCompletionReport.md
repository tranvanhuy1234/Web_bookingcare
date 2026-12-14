# Sửa lỗi nút gửi yêu cầu và hoàn thiện đặt lịch

## Trạng thái bàn giao

Đã sửa mã nguồn, đạt build/lint và 277 frontend tests; kiểm chứng responsive bằng mock tách biệt. Sau khi người dùng cho phép bổ sung dữ liệu trong database hiện tại, đã chuẩn bị đúng case và hoàn thành luồng trên trình duyệt với API thật: HTTP 201, AppointmentId=1, mã **BC-20261214-RJRT6GOO**, trạng thái **Pending / Chờ xác nhận**, chỉ **một POST tạo lịch**.

Không thay backend, API contract, schema, authentication/authorization, SignalR hoặc trạng thái lịch hẹn. Không tạo database test, không migration/reset/drop, không tạo tài khoản hoặc thêm quyền. Dữ liệu kiểm chứng đã được người dùng cho phép cụ thể; chỉ bổ sung hai trường NULL của hồ sơ và tạo một schedule/slot, giữ nguyên các dữ liệu hợp lệ đang có.

## Nguyên nhân nút bị mất

Trong `DoctorAvailability.jsx`, toàn bộ phần tóm tắt và CTA cũ nằm trong điều kiện:

```jsx
selected && specialty && <div>...Tiếp tục đặt lịch...</div>
```

Khi chưa chọn giờ, API trả mảng rỗng, giờ đã qua, đang tải/lỗi, hoặc bác sĩ không có chuyên khoa hợp lệ, `selected`/`specialty` không thỏa điều kiện nên React không tạo nút trong DOM. Đây là điều kiện render, không phải `display:none`, `visibility:hidden` hoặc nút bị footer che.

Ở trang booking riêng, nút cuối đã tồn tại nhưng chỉ ở bước kiểm tra sau hai lần “Tiếp tục”, nhãn cũ là “Xác nhận đặt lịch khám”. Trên trang bác sĩ không có nút cuối vì đó là khu vực chọn lịch dẫn vào route booking có bảo vệ.

Kiểm tra public API chỉ đọc: cả 3 bác sĩ hiện không có ngày trả về giờ khả dụng trong giới hạn 90 ngày. Điều này giải thích việc không thể chọn giờ trong dữ liệu hiện tại. API này không đủ dữ liệu để kết luận bác sĩ nghỉ, lịch bị khóa hay đã hết chỗ.

## Những thay đổi đã thực hiện

- Phần tóm tắt và **GỬI YÊU CẦU ĐẶT LỊCH KHÁM** luôn hiện trên trang bác sĩ. Trước khi chọn giờ nút disabled, kèm “Vui lòng chọn ngày và khung giờ khám để tiếp tục.”
- Chọn giờ hợp lệ làm nút enabled. Nút chuyển sang route booking thật với doctor/specialty/slot/date; `ProtectedRoute` hiện có vẫn điều hướng khách đến login và giữ `returnTo`. Không bỏ qua kiểm tra Patient role.
- Tóm tắt công khai có avatar/tên bác sĩ, chuyên khoa, ngày, giờ, phí từ dữ liệu API/state. Không bịa địa điểm hoặc địa chỉ chưa có trong DTO.
- Nút xác nhận cuối dùng cùng component, đủ chiều rộng, cao tối thiểu 52px, có Calendar Check, hover/focus/disabled/loading. Khi gửi hiển thị spinner và “Đang gửi yêu cầu...”.
- Giữ 3 bước đang có, tận dụng màn hình kiểm tra thông tin; không thêm modal xác nhận trùng chức năng. Không POST khi chỉ chọn lịch hoặc chuyển bước.
- Đơn giản hóa bộ chọn ngày còn một thanh ngày với hai mũi tên và icon Calendar. Input ngày chuyển vào popup. Thanh 5 ngày tự dịch theo ngày đang chọn, bao gồm ngày được chọn ở xa hôm nay và sát giới hạn 90 ngày.
- Trước POST, GET lại giờ trống và kiểm tra cả ID lẫn giờ bắt đầu/kết thúc để không đặt nhầm giờ đã bị thay đổi.
- Kiểm tra cấu trúc AppointmentDto trước khi điều hướng: ID/mã, doctor/specialty/slot, ngày, giờ, trạng thái hợp lệ và phí dạng số. Phản hồi 2xx rỗng/sai cấu trúc không tạo toast thành công.
- POST mất kết nối, lỗi 5xx hoặc JSON lỗi dẫn đến kết quả chưa rõ: giữ thông tin, hướng dẫn kiểm tra danh sách, khóa gửi lại trong luồng hiện tại. Preflight GET lỗi được phân biệt rõ là chưa gửi POST và có thể thử lại an toàn.
- Lỗi hết chỗ/giờ hết hạn/lịch bác sĩ không hợp lệ làm bỏ lựa chọn giờ và tải lại. Giá thay đổi cần xác nhận lại. 401 có hướng dẫn đăng nhập lại ở tab mới để giữ nội dung trong tab đặt lịch.
- Sau thành công, xóa lựa chọn/lý do trong state, khóa gửi lại, dùng `replace` khi chuyển trang kết quả. Khi quay lại trang bác sĩ, hook tải mới giờ trống từ API; danh sách lịch bệnh nhân tải lại từ API khi truy cập.

## Toast và kết quả

`BookingSuccessToast` là phản hồi giao diện ngắn hạn sau kết quả tạo lịch đã được kiểm tra, không phải Notification giả được lưu trữ.

- Hiển thị “Đặt lịch khám thành công!” và “Yêu cầu đặt lịch khám của bạn đã được gửi thành công.”
- Có icon check trong vòng tròn, màu xanh, animation nhẹ, nút đóng, tự ẩn sau 5 giây và cleanup timer.
- Marker điều hướng chỉ chứa ID/thời điểm, được tiêu thụ ngay bằng replace-state; tải lại hoặc mở trực tiếp trang kết quả không phát lại toast.
- Trang kết quả tiếp tục GET chi tiết thật; tên người bệnh lấy từ `/patients/me` vì DTO dành cho Patient không trả trường `Patient` như DTO quản trị. Không đưa hồ sơ/lý do vào navigation state hoặc localStorage.
- Pending hiển thị **“Gửi yêu cầu đặt lịch thành công!”**, badge **“Chờ xác nhận”** và hướng dẫn chờ bác sĩ. Chỉ trạng thái Confirmed mới có nội dung “Lịch khám đã được xác nhận.”

## API đã đối chiếu và sử dụng

| Endpoint | Vai trò |
| --- | --- |
| `GET /api/doctors/{id}` | Bác sĩ, chuyên khoa thực tế, phí, avatar. |
| `GET /api/doctors/{id}/available-slots?date=YYYY-MM-DD` | Đúng một ngày; tải mới và preflight. |
| `GET /api/doctors/{id}/available-dates?fromDate=...&toDate=...` | Chỉ tìm ngày kế tiếp khi người dùng bấm, mỗi truy vấn tối đa 31 ngày. |
| `GET /api/patients/me` | Hồ sơ, kiểm tra thông tin bắt buộc và tên trên kết quả. |
| `POST /api/patient/appointments` | Controller trả HTTP 201 + AppointmentDto sau service/transaction. Payload giữ `{ doctorId, specialtyId, timeSlotId, reason, expectedConsultationFee }`. JWT Bearer qua service hiện có, `retryOn401:false`. |
| `GET /api/patient/appointments/{id}` | Thông tin lịch đã tạo và trạng thái hiện tại. |
| `GET /api/patient/appointments` | Danh sách lịch, kiểm tra kết quả khi chưa rõ. Không tự kết luận tạo thành công từ một request chưa rõ. |
| `GET /api/notifications` và `/api/notifications/unread-count` | Làm mới NotificationContext sau tạo lịch; chỉ đọc dữ liệu backend. |

Đã đọc `PatientAppointmentsController`, DTO Appointment/Schedule, `AppointmentService`, `AppointmentAccess`, mapping, Notification handler/creator/repository và các route guard. Service backend tạo lịch ở Pending, kiểm tra profile/slot/trùng lịch/fee, thực hiện qua UoW; frontend không thay quy tắc này.

## Notification và SignalR

- Backend đã có `AppointmentNoticeKind.Created`. `NotifyAsync` flush ID và gọi handler trong cùng transaction.
- Handler tạo thông báo cho Patient và Doctor; creator có khóa dedup và khóa theo sự kiện/người nhận. Frontend không POST tạo Notification và không thêm bản ghi giả.
- Sau thành công, trang kết quả gọi `NotificationContext.refreshNotifications()` một lần để đọc lại danh sách/số chưa đọc. Cơ chế SignalR invalidation/reconnect hiện có giữ nguyên; không sửa Chat.
- Trong kiểm chứng thật, hosted workers/email tắt theo TestingGuide. Notification repository chỉ hiển thị bản ghi đã publish; vì vậy việc có bản ghi chờ dispatch không đồng nghĩa đã hiện trên chuông hoặc đã gửi realtime/email. Không bật worker toàn cục để tránh xử lý recipient/dữ liệu ngoài case được phép.
- Kiểm chứng mock chứng minh frontend phản ứng với dữ liệu notification mới và count mới, không chứng minh phát SignalR/SMTP thật.

## File tạo mới

- `frontend/src/components/appointment/BookingRequestButton.jsx`.
- `frontend/src/components/appointment/BookingSuccessToast.jsx`.
- `frontend/src/utils/bookingResponse.js`.
- `frontend/src/test/BookingCompletion.test.jsx` — 16 case.
- `frontend/src/test/bookingTestHelpers.js`.
- `scripts/Verify-AuthorizedBooking.mjs` — thao tác operator cho đúng case được phép, nhận credentials qua stdin, không ghi credentials; journal chặn tự lặp lại mutation khi kết quả chưa rõ.
- `scripts/Prepare-ApprovedBookingData.ps1` — operator chuẩn bị đúng hồ sơ/khung giờ đã được cho phép, có transaction và guard không ghi đè; không INSERT Appointment, không sửa password/role.
- Báo cáo này và `docs/BookingLiveVerification.json` ghi trạng thái kiểm chứng thực tế.

## File đã sửa trong đợt này

- `frontend/src/components/schedule/DoctorAvailability.jsx` — sửa điều kiện render, CTA/tóm tắt luôn hiện.
- `frontend/src/pages/public/DoctorDetailPage.jsx` — truyền doctor thật cho phần tóm tắt.
- `frontend/src/components/appointment/BookingDatePicker.jsx` — bỏ điều khiển trùng bên ngoài popup, đồng bộ dải ngày nhanh.
- `frontend/src/components/appointment/BookingForm.jsx` — nút gửi/loading/error/điều hướng kết quả.
- `frontend/src/hooks/useBooking.js` — response validation, preflight thời gian, chống gửi lại, xử lý lỗi.
- `frontend/src/pages/patient/BookingSuccessPage.jsx` — transient toast, profile read và notification refresh.
- `frontend/src/components/appointment/AppointmentDetail.jsx` — nội dung kết quả theo trạng thái thật.
- `frontend/src/components/ui/Icon.jsx` — thêm Calendar Check, giữ icon khác.
- `frontend/src/styles/day-booking.css` — CTA, date toolbar, toast và responsive trong phạm vi đặt lịch.
- `frontend/src/test/AppointmentManagement.test.jsx`, `ScheduleManagement.test.jsx`, `DayBooking.test.jsx` — tương tác mới; thêm 6 case hồi quy vào DayBooking.
- `scripts/Preview-DayBookingUI.mjs`, `Preview-AppointmentUI.mjs` — kiểm chứng UI mới; API/auth/Hub đều mock trong hai preview này.

Các thay đổi backend giai đoạn 13/14 và Premium UI vốn có trong git status không phải chỉnh sửa của nhiệm vụ này.

## Kết quả kiểm tra

Đã đọc `docs/TestingGuide.md` trước khi bổ sung/running test. Không cài package hoặc browser mới.

| Kiểm tra | Kết quả |
| --- | --- |
| Frontend build | PASS; Vite 327 modules, entry 490.29 kB / gzip 141.21 kB; CSS 91.88 kB. |
| Frontend lint | PASS, không còn cảnh báo. |
| Frontend tests | **277/277 PASS, 31 files**, tăng 22 case so với lần bàn giao trước. Bao gồm hồi quy Notification/Chat/Auth đang có. |
| `Preview-DayBookingUI.mjs` | **102 checks PASS, 47 ảnh, 0 runtime errors**, 3 POST mock ở RAM: conflict, mất mạng, thành công. |
| `Preview-AppointmentUI.mjs` | PASS: guest login return, đặt lịch/kết quả, danh sách bệnh nhân, modal bác sĩ, danh sách admin; 1 mocked create, không overflow mobile, 0 runtime errors. |
| Responsive | 360, 390, 430, 768, 1024, 1440, 1920px. CTA công khai được kiểm tra hit-test không bị cắt/che, chiều cao >=48px; popup trong viewport; không tràn ngang. |
| Public API thật | GET doctor và available-dates thành công; cả 3 bác sĩ chưa có giờ khả dụng trong 90 ngày ở thời điểm kiểm tra. |
| API thật có xác thực | **PASS**: đăng nhập thật bằng Patient, chọn giờ trong UI, kiểm tra hồ sơ/giá, POST tạo Appointment **201**, toast/kết quả đúng Pending, xem lịch trong danh sách không F5, public API/UI loại giờ đã đặt. **1 POST Appointment**, không có POST Schedule; schedule/slot chuẩn bị bằng SQL operator đã được cho phép. |
| SELECT đối chiếu dữ liệu thật | **1 Appointment** đúng patient/doctor/slot, status=0, **1 lịch Pending/Confirmed duy nhất trên slot**; **2 Notification** cho AppointmentId1, cả hai đang chờ publish; user vẫn chỉ có Patient role. |
| Backend build/unit | Không chạy lại: không sửa backend. API kiểm chứng chạy từ bản Release hiện có. |
| SQL integration/E2E launcher cũ | Không chạy, giữ guard. Không tạo DB test hoặc reset/migrate dữ liệu. |
| Realtime publish/SMTP | **Không chạy** vì worker/email tắt. Đã xác nhận lưu Notification thật; chưa chứng minh phát realtime/email. Không tính mock là bằng chứng của hai phần này. |

Browser preview kiểm tra: CTA disabled/enabled, đổi ngày/chuyên khoa, stale response, preflight hết giờ, POST409, mất mạng, double confirm chỉ một POST mock, đúng payload, toast sau create, không phát lại toast khi reload, đọc count mới, danh sách lịch và giờ vừa đặt bị loại khỏi dữ liệu API mới.

## Ảnh trước và sau

- Trước: [trang bác sĩ khi chưa có lịch, CTA bị ẩn](screenshots/day-booking/public-empty-390.jpg), [bộ chọn ngày cũ](screenshots/day-booking/booking-select-1440.jpg).
- Sau: [CTA luôn hiện, chưa chọn giờ](screenshots/booking-completion/public-empty-390.jpg), [đã chọn giờ](screenshots/booking-completion/public-selected-390.jpg).
- [Thanh ngày và booking desktop](screenshots/booking-completion/booking-select-1440.jpg), [calendar mobile](screenshots/booking-completion/calendar-390.jpg).
- [Kết quả kèm toast desktop](screenshots/booking-completion/success-1440.jpg), [mobile](screenshots/booking-completion/success-390.jpg), [102 kết quả chi tiết](screenshots/booking-completion/results.json).

Các ảnh preview có nhãn Minh họa, dùng fixture tách biệt trong script. Ứng dụng thực vẫn gọi API hiện có; không thay dữ liệu thật bằng fixtures.

## Case thật đã được người dùng cho phép và kết quả

Người dùng đã cho phép đúng một khung giờ và một lịch:

- Bác sĩ An Minh (Mẫu), doctorId=1, chuyên khoa Nội tổng quát.
- 14/12/2026, 09:00–09:30, phí 200.000đ.
- Lý do “Kiểm chứng chức năng đặt lịch”.
- Tài khoản bệnh nhân do người dùng cung cấp; thông tin đăng nhập chỉ giữ trong bộ nhớ, không lưu trong báo cáo/journal/source.

API kiểm chứng cổng 5002 được chạy với process-only `Audit__Enabled=false`, `Notification__EnableHostedWorkers=false`, `Notification__EnableEmailNotifications=false`; frontend kiểm chứng 5174 dùng API này. Không sửa appsettings lưu trên đĩa, không dừng website chính 5173/5000. Đã đóng các tiến trình/browser kiểm chứng phụ sau khi hoàn tất; website chính vẫn chạy.

Ban đầu tài khoản đăng nhập được nhưng thiếu ngày sinh/giới tính và chỉ có Patient role. Sau đó người dùng yêu cầu rõ **“tôi cho phép bạn tạo dữ liệu trong db bạn có thể tạo để test luồng”**. Vì vậy đã chuẩn bị dữ liệu bằng quyền operator của database, không thêm Admin cho tài khoản bệnh nhân và không giả token/phiên:

- PatientId=10: chỉ bổ sung `DateOfBirth=2000-01-01`, `Gender=2` (Khác) khi trường còn NULL. Đây là **dữ liệu kiểm chứng**, không phải thông tin cá nhân đã được xác minh. Số điện thoại, tên, địa chỉ, mật khẩu, role và các giá trị đã có được giữ nguyên.
- DoctorScheduleId=1, TimeSlotId=1: chỉ ngày/giờ đã được duyệt, note ghi rõ mục đích kiểm chứng.
- AppointmentId=1 **được tạo bởi API thật từ giao diện**, không INSERT Appointment bằng SQL. API xác thực JWT/Patient và chạy validator/UoW/backend transaction bình thường.
- Phí 200.000đ, mã **BC-20261214-RJRT6GOO**, trạng thái=0. Không chuyển sang Confirmed/Completed.
- Backend tạo 2 Notification trong nghiệp vụ hiện có. Cả hai `PublishedAt=NULL`; không tự publish/send và không tăng count giả trên giao diện.

Lần chuẩn bị SQL đầu có lỗi tên cột kiểm tra `Patients.IsDeleted`; lỗi biên dịch từ chối trước khi ghi. Đã đọc schema thật và SELECT xác nhận schedule count=0, hai trường vẫn NULL, rồi sửa thành `Patients.IsActive` và thực hiện thành công. Một lần chờ UI trước POST bị timeout; chưa có POST ở lần đó. Các lần xác thực/chẩn đoán giữ trong journal, không tính là tạo nhiều lịch. Sau khi API đã trả 201, guard không cho gửi lại.

Dữ liệu đã được giữ lại, không xóa/hủy lịch hoặc khôi phục hồ sơ sau kiểm chứng. Người dùng có thể sửa hai trường hồ sơ kiểm chứng bằng thông tin chính xác trên form hiện có. Khung giờ vừa đặt không còn được hiển thị vì đã có một Appointment Pending; đây là dữ liệu cập nhật từ API, không phải lỗi nút bị ẩn.

Ảnh thật đã che một số vùng chứa thông tin tài khoản/người bệnh bằng mask của Playwright; vùng màu che không phải CSS của ứng dụng:

- [Xác nhận thật](screenshots/booking-live/confirmation-1440.jpg).
- [Kết quả thật desktop, kèm toast](screenshots/booking-live/success-1440.jpg).
- [Kết quả thật mobile](screenshots/booking-live/success-390.jpg).
- [Danh sách lịch thật](screenshots/booking-live/patient-list-390.jpg).
- [Journal chi tiết](BookingLiveVerification.json).

Giới hạn còn lại: một case thành công không chứng minh concurrency/rollback/constraint của mọi trường hợp SQL. API công khai vẫn không trả sức chứa/giờ đã khóa/địa điểm khám; không bịa những trường đó. Hosted worker/SMTP/realtime publish chưa được chạy trong lượt này.
