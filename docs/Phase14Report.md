# Giai đoạn 14 — Dashboard & Statistics

Ngày 11/12/2026, GMT+7. Đã triển khai Dashboard cho Admin, Doctor và Patient theo phạm vi từ kiến trúc/repository hiện có. Người dùng chưa cung cấp prompt chi tiết riêng cho giai đoạn14; báo cáo mô tả đúng chức năng đã làm, không gán số50chức năng hoặc yêu cầu chưa nhận.

## Kết quả triển khai

| Vùng | Chức năng |
|---|---|
| Admin | Thống kê lịch hẹn toàn hệ thống và số tài khoản/bác sĩ/bệnh nhân/chuyên khoa đang hoạt động |
| Doctor | Thống kê lịch hẹn thuộc hồ sơ bác sĩ của chính người đăng nhập |
| Patient | Thống kê lịch hẹn thuộc hồ sơ bệnh nhân của chính người đăng nhập |
| Bộ lọc | Ngày khám inclusive, mặc định30ngày, tối đa366ngày; nhóm ngày/tháng; presets7/30/90ngày |
| Chỉ số | Tổng lịch, chờ/xác nhận/hoàn thành/hủy, tỷ lệ hoàn thành; response đủ7trạng thái |
| Biểu đồ | Trạng thái, xu hướng có ngày trống0, top10chuyên khoa; có bảng số liệu thay thế |
| Hiện tại | Số lịch hôm nay, top5lịch Pending/Confirmed chưa bắt đầu, link detail theo role |
| Giao diện | Loading/error/retry/empty, responsive, abort request cũ, xóa dữ liệu khi đổi account |
| Truy cập nhanh | Lịch hẹn/lịch làm việc/đặt lịch/Chat/Notification/Audit theo role; giữ đổi mật khẩu/phiên/chuyển khu vực |

Không triển khai payment/billing hoặc coi phí khám là doanh thu đã thu, export, analytics realtime, worker/cache server hoặc schema mới.

## Backend và API

Thêm IDashboardService, DashboardService, Dashboard DTO/query/scope và DashboardController. Mở rộng IStatisticsRepository/StatisticsRepository hiện có, giữ các phương thức cũ; không tạo generic repository khác hoặc IQueryable ra Application.

Ba API GET:
- /api/admin/dashboard — AdminOnly.
- /api/doctor/dashboard — DoctorOnly.
- /api/patient/dashboard — PatientOnly.

Query fromDate/toDate/groupBy day hoặc month. Service kiểm tra account/role hiện hành, resolve profile theo UserId server, không nhận ID người khác từ client. Account inactive/deleted/locked bị chặn; profile thiếu/Doctor deleted bị chặn; profile inactive được đọc lịch sử của mình. Admin không tự được quyền đọc DashboardDoctor nếu không có role/profile tương ứng.

SQL scope theo DoctorId/PatientId được áp dụng trước group/order/take. AsNoTracking, aggregate/projection tối thiểu; không reason/medical/PII/Chat hoặc User graph. Counts quản trị chỉ query/return với Admin và UI còn kiểm tra role.

Có5query cố định cho Doctor/Patient,9choAdmin; không N+1 hoặc parallel EF trên cùng context. Giới hạn7statusrows/366dailyrows/10specialtyrows/5upcomingrows. No-store và rate limiter hiện có, không SaveChanges/UoW hoặc success audit khi đọc.

## Quy tắc tính số liệu

- Period metrics dùng WorkDate của lịch khám, không CreatedAt.
- Total là số bản ghi Appointment. Rescheduled cũ và replacement mới tính hai bản ghi; không đếm lượt khám duy nhất.
- CompletionRate = Completed/Total*100, round2; Total0 ->0. Không phải chất lượng điều trị hoặc tỷ lệ trong nhóm đã kết thúc.
- Current status của record dùng để phân nhóm; không dựng lại status tại thời điểm lịch sử.
- Trend tháng chỉ cộng ngày trong khoảng chọn; bucket đầu/cuối có thể là tháng chưa đầy đủ.
- TodayAppointments đếm mọi trạng thái hôm nay, độc lập bộ lọc.
- Upcoming Pending/Confirmed và StartTime chưa tới, sort WorkDate/StartTime/Id ASC, top5 độc lập period.
- Active counts là hiện tại, không theo date filter; account/profile phải đủ điều kiện như tài liệu thiết kế.
- Các SELECT tuần tự không cùng snapshot transaction; dữ liệu có thể thay đổi giữa query. Không là sổ cái hoặc báo cáo tài chính.

## Frontend và bảo mật

Thay ba placeholder bằng wrappers lazy-load DashboardPage dùng chung, vẫn giữ routes/layouts/role guards. Dùng apiClient/Fetch, local hook, không chart package/Redux/Context mới. Initial dataset từ API, không demo data trong sản phẩm.

Biểu đồ CSS có label/count bằng text và table alternative. Filter controlled, request khi Apply/preset/refresh; abort và alive guard chống stale response. Session key userId+sid/role làm sạch dữ liệu account cũ. Lỗi không dựng số0giả, có retry. Không localStorage hoặc polling.

Counts Admin không xuất hiện trong Dashboard cá nhân. Upcoming chỉ dữ liệu lịch tối thiểu, link detail backend vẫn kiểm tra ownership. Audit giai đoạn13 có thể ghi denied Admin GET, nên API smoke dùng process-only Audit__Enabled=false; không sửa default.

## Kiểm chứng

| Kiểm tra | Kết quả |
|---|---|
| Backend Release build | Đạt,0warning/0error |
| Safe backend tests |670/670,0failed,0skipped trong filter an toàn |
| Dashboard backend cases |37mới; còn lại633hồi quy trước |
| Nhóm backend |650UnitTestsnamespace +20metadata/DI |
| Frontend Vitest |232/232,27files;17case Dashboard mới |
| Frontend build/lint |Đạt;lint0warning |
| Production SQL translation |Scope, COUNT/GROUP BY/order/TOP và minimal projection, không mở SQL |
| EF pending model changes |Không thay đổi |
| Protected migration/snapshot/SQL hashes |18/18không đổi |
| Swagger |Đúng3GET Dashboard |
| Unauthenticated requests |Cả3trả401, Health Healthy |
| UI mock preview |Ba role, filter7ngày, bảng, link đúng role, không global counts cá nhân |
| Responsive preview |390x844 và1440x900 không tràn ngang, runtimeErrors[] |

Frontend regression vẫn có warning React duplicate key20 từ fixture ScheduleManagement cũ; tests đạt, không che warning thành fullstack proof.

Preview-DashboardUI.mjs chặn mọi API/auth/Hub, dùng Chromium đã cài. Không là live authenticated/fullstack. Metadata ToQueryString không chứng minh aggregate đúng trên dataset thật hoặc hiệu năng SQL.

Không chạy SQL integration/E2E có cơ chế tạo DB; default filter chỉ unit/metadata/DI. 0skipped không có nghĩa đã chạy SQL tests. Không tạo Appointment giả hoặc login thật để kiểm chứng.

## Database và dung lượng

SELECT sau smoke:19bảng nghiệp vụ,8migration;AuditLogs0,Appointments0,Messages0. Không schema/index/column/seed/migration/data writes, SQL container/backup/SQLite/testDB mới. Không dọn database/privatefiles/log/dependencies/artifacts hoặc cài package/browser.

Notification workers/email vẫnfalse, Audit mặc địnhtrue trong source. Host tạm5002 đã dừng, Vite hiện có được giữ; không reset/commit/push Git hoặc ghi đè thay đổi giai đoạn13.

Build baseJS496.84kB/gzip140.76, Dashboardlazy9.33/3.45, CSS22.68/5.76kB. Đã lazy-load để tránh cảnh báo chunk lớn, không tăng ngưỡng giả.

## File chính và phạm vi ảnh hưởng

- Application DTOs/Dashboard, Interfaces/Services/IDashboardService, Services/Dashboard/DashboardService.
- IStatisticsRepository/StatisticsRepository mở rộng query; không đổi business services khác.
- API DashboardController, Application DI.
- Frontend dashboardService/useDashboard, DashboardPage/DashboardChart, dashboard.css, ba entrypage và main CSS.
- Tests UnitTests/Dashboard, DashboardApi/DashboardManagement, Preview-DashboardUI.mjs.
- Docs DashboardStatisticsDesign.md, DashboardAPI.md, FrontendDashboard.md, Phase14Verification.txt và tài liệu dự án.

Không sửa Auth/Appointment/Review/Chat/Audit business logic hoặc model. Các thay đổi giai đoạn13 có sẵn trong workingtree được giữ nguyên.

## Hướng dẫn sử dụng và giới hạn còn lại

Chạy backend5000/frontend5173 theo hướng dẫn hiện có. Đăng nhập bằng tài khoản hợp lệ của vai trò, mở /admin, /doctor hoặc /patient. Chọn ngày và Apply; đổi group hoặc dùng preset, xem bảng, refresh và link lịch.

Chưa kiểm chứng authenticated HTTP/ownership trên SQL thật, aggregate có dữ liệu thật, fullstack hoặc load/concurrent consistency. Cần người dùng chỉ định dữ liệu/tài khoản thử được phép; không tự tạo DB/data để đạt tiêu chí.

Manual pending:
1. Admin counts với account/profile active/inactive/deleted/lockout.
2. Hai Doctor/Patient khác nhau không xem số liệu của nhau, multi-role scopes.
3. WorkDate khác CreatedAt và tất cả7trạng thái.
4. Zero/full dataset, default30ngày, ngày366/367, partial month và clinic midnight.
5. Top10/tie-break, upcoming top5/đúng giờ/không lịch đóng.
6. Unauthorized/session revoked, stale request/account switch.
7. Đối chiếu aggregate với dữ liệu SQL thật và tải truy vấn.
8. Responsive/keyboard trên môi trường người dùng.

Dừng giai đoạn14. Chưa triển khai giai đoạn15 — Testing & Deployment.
