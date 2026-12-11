# Frontend Appointment Management

Giữ React JavaScript/Vite/Fetch/Context/Router, không package mới. Dùng apiClient/AuthContext/ProtectedRoute/RoleRoute/Modal/Pagination, các hook/profile/catalog/date/time sẵn có.

## Booking và Guest

DoctorDetail→DoctorAvailability có specialty selector và link từng slot tới /booking/:doctorId, query chỉ specialtyId/slotId/date. Không reason, token hoặc Patient info trong URL. Chọn giờ không giữ chỗ.

ProtectedRoute giữ internal returnTo; LoginPage, RegisterPage và PublicRoute dùng bookingReturnUrl whitelist đường dẫn booking để quay lại đúng form sau đăng nhập. Không open redirect, không tự cấp rolePatient hoặc auto-create. User chỉ Doctor/Admin gặp RoleRoute403. PublicRoute cũng cần giữ returnTo để tránh redirect trang mặc định khi AuthContext vừa cập nhật.

BookingForm dùng useBooking,3bước: chọn lịch→Patient/reason→review. Tải lại public Doctor/fee/availability và profile, chỉ dùng slot thực từ API. Đổi ngày/specialty reset selection. Profile thiếu dẫn tới các trang User/Patient hiện có, kèm return link về booking; form không tự sửa profile. Reason chỉ ở bộ nhớ component.

Các nút Next/Confirm có key khác nhau để DOM button không đổi từ typebutton thành submit trong cùng native click; chỉ bước cuối gửi create. useRef chặn submit lặp và fieldset busy. Đã kiểm tra hành vi này trên Chromium bằng toàn bộ API mock.

Fee đổi: giữ giá cũ trong thông báo, cập nhật giá mới, yêu cầu click xác nhận mới. Slot hết: reload, bỏ selection, về bước chọn, giữ reason. Overlap: cho chọn giờ khác. Incomplete profile: về bước thông tin. Network chưa rõ: hướng dẫn kiểm tra MyAppointments trước khi đặt lại; không nói chắc rằng chưa tạo.

Success page /booking/success/:id tải API detail với ownership, không phụ thuộc Router State. Hiển thị mã, thông tin, fee đã lưu, trạng thái hiện tại và copy-code/link lịch cá nhân.

## Portal

Patient /patient/appointments và /:id: card, status/date/upcoming/history/page, chi tiết, cancel/reschedule và history. Doctor tương tự dưới /doctor, có keyword/today/confirm/reject/cancel/complete/no-show. Admin dưới /admin có Doctor/Patient/Specialty/date/status/fee/sort và toàn bộ thao tác được duyệt. Không Admin create hộ, Doctor reschedule hoặc deleteAppointment.

AppointmentListPage/AppointmentDetail/AppointmentActions/Timeline được chia sẻ theo role. Card dùng DoctorAvatar, status mapping tập trung, hiển thị fee snapshot. Doctor/Admin detail có Patient name/phone/DOB/gender cần thiết. Không form khám bệnh/đơn thuốc/review giả.

Status modal dùng chung form nhưng giữ nhãn/nghĩa Cancel và Reject riêng, reason bắt buộc<=500, gửi token đang đọc, busy/error. Reschedule modal giữ Doctor/Specialty, chọn slot mới từ availability, fee hiện hành và reason<=1000; giữ lịch cũ trên lỗi, chỉ navigate sang lịch mới khi API xác nhận.

Timeline dùng API thật, không tự dựng từ status, phân trang và timestamp hiển thị timezone phòng khám. Old/new links vẫn được API kiểm tra quyền. Các flags CanAction từ backend chỉ dùng gợi ý, backend quyết định cuối.

Admin catalog filters cho phép active/inactive bằng prop activeOnly=false, còn các picker tạo lịch của giai đoạn8 giữ mặc định activeOnly=true. Profile soft-deleted có thể không xuất hiện ở catalog mặc định; lịch sử vẫn có trong list/detail và backend hỗ trợ ID filter. Không thay đổi business rule module catalog.

## API/hooks, privacy

appointmentService chỉ có create ở Patient, reschedule ở Patient/Admin, read/transition/history theo portal. Mọi write đặt retryOn401=false, không để refresh replay Create/Reschedule/status. Read giữ auth/AbortSignal và refresh logic hiện có. Không client mới hoặc token storage.

useAppointments reuse debounce400ms/resetpage/cancel từ useProfileList. useAppointmentDetail reuse detail hook; useAppointmentHistory có adapter memo theo role/id và pagination. useBooking gom load/select/step/fee/profile/error/submit. Read cũ được abort/ignore khi đổi Doctor/date/unmount. Date param kiểm tra calendar string hợp lệ; không đổi giờ khám theo timezone trình duyệt.

Reason/cancellation/history note hiển thị plain JSX, không dangerouslySetInnerHTML. Không private health info trong URL/browser storage/log. API NoStore, component state không cache lâu. UI mô tả mặc định2giờ; server options và CanAction là thẩm quyền cuối nếu cấu hình thay đổi.

## Kiểm thử

21 case mới RTL/API, tổng87/12file: wizard/final-only/no duplicate, gender0/profile incomplete, fee reconfirm, lost slot/reason retained, date reset, network unknown, safe return/public route, public link, card/success/timeline/cancel conflict, reschedule và historical filters, write replay disabled/read abort.

scripts/Preview-AppointmentUI.mjs dùng Chromium đã có, mock mọi /api cả auth và writes: Guest→Login→Booking, không auto-create,3bước→một mockedcreate→success, Patient cards/Doctor reject modal/Admin table và mobile390px. Đây là UI preview, không là fullstackSQL/E2E trên dữ liệu thật. Bộ E2E cũ vẫn bị chặn.
