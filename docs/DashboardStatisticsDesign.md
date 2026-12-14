# Dashboard & Statistics — giai đoạn 14

## Phạm vi

Giai đoạn14 được người dùng yêu cầu trực tiếp, chưa có prompt chức năng chi tiết riêng. Phạm vi được xác định từ kiến trúc/repository thống kê hiện có: thay ba trang lời chào bằng Dashboard theo vai trò, chỉ đọc, không schema mới.

- Admin: tổng quan lịch hẹn toàn hệ thống và số tài khoản/bác sĩ/bệnh nhân/chuyên khoa hiện đang hoạt động.
- Doctor: thống kê lịch hẹn thuộc hồ sơ bác sĩ của người đang đăng nhập.
- Patient: thống kê lịch hẹn thuộc hồ sơ bệnh nhân của người đang đăng nhập.
- Lọc ngày khám, nhóm xu hướng theo ngày/tháng, phân bố trạng thái, 10chuyên khoa nhiều lịch nhất, tối đa5lịch sắp tới và liên kết use case hiện có.
- Không thêm payment/billing hoặc diễn giải phí khám thành doanh thu đã thu; không export, realtime statistics, cache server, worker, schema hoặc dashboard y tế mới.

Đây là phạm vi thực tế đã triển khai, không tuyên bố hoàn thành một prompt50chức năng chưa được cung cấp.

## Kiến trúc

Application có IDashboardService, DashboardService và DTO trung lập. Service kiểm tra UserManagementGuard, role hiện tại, lấy profile theo UserId server-side. Không nhận DoctorId/PatientId/UserId từ query hoặc frontend. Admin gọi routeDoctor vẫn phải có roleDoctor và profile của chính mình.

IStatisticsRepository hiện có được mở rộng một phương thức GetDashboardAsync; các phương thức cũ được giữ nguyên. StatisticsRepository dùng scoped query, AsNoTracking, COUNT/GROUP BY, projection tối thiểu, TOP5/TOP10. IQueryable chỉ private ở Infrastructure, không đi ra Application.

DashboardController có ba GET với AdminOnly/DoctorOnly/PatientOnly. Không gọi SaveChanges/UoW hoặc tạo audit thành công cho lần xem Dashboard. Unauthorized Admin request vẫn có thể tạo security audit theo giai đoạn13, nên smoke phải tắt audit riêng tiến trình.

Frontend tái sử dụng apiClient, auth, role routes và layouts. Ba entrypage lazy-load DashboardPage dùng chung, hook state cục bộ theo userId+sid/role, không thêm Context hoặc thư viện chart. CSS bar chart có text labels và tùy chọn bảng.

## Quyền và dữ liệu lịch sử

Account phải active, chưa deleted, không lockout, có role hiện tại; JWT/session validator hiện có chạy trước service. Doctor/Patient cần profile của chính mình. Doctor profile deleted không được dùng dashboard. Profile inactive còn được đọc thống kê lịch sử; không làm phát sinh quyền ghi.

Phạm vi lịch hẹn được lọc bằng FK DoctorId/PatientId trong SQL trước group/order/take. Không ẩn lịch sử chỉ vì account/profile/chuyên khoa liên quan đã ngừng hoạt động hoặc xóa mềm. Admin tổng hợp toàn bộ lịch hẹn còn trong database. Upcoming chỉ chứa mã lịch, ngày/giờ, trạng thái và tên chuyên khoa; không reason, phone, DOB, medical fields, patient/doctor names, chat hoặc file.

Counts quản trị chỉ query/return với roleAdmin. Service còn loại Counts khỏi responseDoctor/Patient nếu repository implementation trả nhầm; UI cũng không render khối này cho vai trò khác.

## Quy ước thống kê

Mọi period metric dùng ngày khám TimeSlot.DoctorSchedule.WorkDate, không CreatedAt. Khoảng ngày inclusive, mặc định30ngày đến hôm nay của ScheduleClock/clinic timezone, tối đa366ngày. From>To, boundary nguy hiểm hoặc group không hợp lệ trả400.

Bảy trạng thái được trả đủ, thiếu thì0. Total là số bản ghi Appointment; lịch cũ Rescheduled và lịch mới là hai bản ghi, không gộp thành lượt khám duy nhất. CompletionRate = Completed/Total*100, round2, total0 ->0; không phải tỷ lệ chất lượng điều trị hoặc tỷ lệ trên các lịch đã kết thúc.

Trend ngày điền0 cho ngày trống; tháng cộng các ngày trong phần giao với khoảng lọc, kể cả tháng đầu/cuối chỉ có một phần. Service chỉ xử lý tối đa366daily rows; không tải tất cả Appointment về RAM.

Top10specialty: count mọi trạng thái trong period, sort CountDESC/SpecialtyIdASC. Tên chuyên khoa là tên hiện tại.

TodayAppointments là mọi trạng thái có WorkDate=hôm nay, không phụ thuộc period filter. Upcoming là Pending/Confirmed chưa bắt đầu (date>today hoặc date=today/start>now), sắp WorkDate/StartTime/Id ASC, Take5, độc lập period filter; không bao gồm lịch đang diễn ra hoặc đã hủy.

Counts quản trị là số lượng hiện tại, không theo period:
- Account active, !deleted, không lockout.
- Doctor active, !deleted, account đủ điều kiện và có roleDoctor.
- Patient active, account đủ điều kiện và có rolePatient.
- Specialty active, !deleted.

## Hiệu năng và consistency

GETDoctor/Patient dùng5query cố định: statuses, daily, top10specialty, todaycount, upcoming5. Admin thêm4countquery. Không N+1/per-card call, không parallel EF operation trên cùng DbContext. Max366dayrows,7statusrows,10specialtyrows,5upcomingrows; không endpointGetAll.

Không thêm index, migration, sensitive logging hoặc transaction ghi. Các SELECT chạy lần lượt theo isolation hiện có, không đảm bảo cùng snapshot khi dữ liệu thay đổi giữa các query. GeneratedAtUtc là thời điểm hoàn thiện response; số liệu có thể thay đổi sau đó, không phải sổ cái hay báo cáo tài chính.

Rate limiter auth hiện có, no-store. Client chỉ fetch khi mở trang/áp dụng/refresh, không polling/SignalR; hủy request khi đổi filter/account/route.

## Kiểm chứng

Unit/fake kiểm tra role/profile/ownership, range/group/default timezone, zero fill, summary/ratio/month boundary. ToQueryString trên các production query kiểm tra GROUP BY/COUNT/TOP/order/scoped SQL mà không mở connection. Frontend service/hook/component tests và preview toàn API/auth/Hub mock kiểm tra filters/chart/table/role/count/privacy/stale response/layout.

Không dùng SQL integration bị guard, không tạo testDB hoặc Appointment giả trên BookingCareDB. Chưa chạy aggregate có dữ liệu thực, authenticated fullstack hoặc load/concurrency test. Xem Phase14Report.md/Phase14Verification.txt.
