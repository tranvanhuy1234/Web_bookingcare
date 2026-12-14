# BookingCare — báo cáo redesign giao diện
## Cập nhật ảnh ngày 12/12/2026
- Đã đọc lại bản yêu cầu 6fcaa3db-55ff-4c77-86e3-4d6c7047e22d và đối chiếu báo cáo, component hiện tại.
- Ba ảnh internet đã tải trước đó được sao chép từ thư mục image vào frontend/src/assets/images/stock, kèm SOURCES.txt ghi nguồn Pexels. Không xóa các bản gốc.
- Trang chủ dùng doi-ngu-y-te.jpg; layout xác thực dùng bac-si-tu-van.jpg. kham-nhi.jpg giữ làm tài nguyên dự phòng, chưa đưa vào UI.
- StockImage bổ sung fallback ảnh nội bộ nếu ảnh stock lỗi. Ảnh minh họa có alt text, kích thước, caption và lazy-loading theo vị trí.
- Avatar bác sĩ/ảnh chuyên khoa vẫn lấy từ API, không gán người trong ảnh stock vào hồ sơ bác sĩ thật, không cập nhật dữ liệu SQL để lấp ảnh trống.
- Trạng thái nghiệm thu: đã triển khai nền tảng giao diện và các trang trọng tâm; nhiều trang CRUD nhận theme/layout dùng chung. Chưa nghiệm thu từng màn hình ở tất cả viewport; chưa xác minh authenticated fullstack/SignalR hoặc thao tác ghi SQL thật. Không tuyên bố hoàn thành 100% tiêu chí thương mại.
- Kiểm tra sau cập nhật ảnh: frontend build/lint PASS, 235/235 Vitest trong 28 file PASS. Entry JS 494.75 kB / gzip 142.18 kB. Không chạy lại backend vì không sửa backend.
- scripts/Preview-StockImages.mjs PASS: ảnh trang chủ/xác thực tải được, không tràn ngang tại 390/1440, fallback hoạt động khi chặn tải ảnh đội ngũ; không runtime error. API/auth/Hub đều mock. Ảnh bằng chứng: docs/screenshots/redesign/stock-{home,login}-{390,1440}.jpg. Ảnh bên trái form xác thực chủ động ẩn ở mobile theo thiết kế hiện có.

Ngày: 11/12/2026. Phạm vi: frontend hiện có trong D:/datlichkhambenh.

## 1. Tổng quan
Áp dụng nhận diện BookingCare xanh dương, nền sáng, typography tiếng Việt, card/form/bảng nhất quán. Thiết kế lại trang chủ, header/footer, danh sách và hồ sơ bác sĩ, bố cục xác thực và các khu vực làm việc. Các trang nghiệp vụ dùng theme chung; giữ component, hook, validation, phân quyền và dịch vụ API hiện hữu.
Đây là thay đổi giao diện của dự án hiện tại, không tạo ứng dụng mới. Không thay đổi backend, DTO, database schema hoặc migration trong lượt redesign này. Workspace đã có thay đổi giai đoạn 13/14 từ trước; không reset hoặc ghi đè các thay đổi đó.

Tham chiếu thiết kế đã đọc:
- https://medpro.vn/
- https://medpro.vn/dich-vu-y-te/dat-kham-tai-co-so
- https://medpro.vn/dich-vu-y-te/dat-kham-theo-bac-si
- https://medpro.vn/quy-trinh

Tham khảo phân cấp nội dung, tìm kiếm, nhóm dịch vụ và quy trình. Không sao chép logo/ảnh/nội dung thương mại Medpro. Trình duyệt không tải được bốn lượt chụp trang tham chiếu; nghiên cứu dùng nội dung đọc được qua công cụ web. Không có screenshot Medpro làm bằng chứng đối chiếu pixel.

## 2. Trang và phạm vi trình bày
| Nhóm | Route | Thay đổi |
|---|---|---|
| Trang chủ | / | Hero ảnh gốc, tìm kiếm bác sĩ/chuyên khoa, liên kết dịch vụ thật, dữ liệu API, hướng dẫn 4 bước |
| Bác sĩ | /doctors | Breadcrumb, bộ lọc trái desktop, drawer mobile, số kết quả, skeleton, retry, xóa lọc |
| Hồ sơ bác sĩ | /doctors/:id | Hai cột desktop, thông tin và lịch khám, giữ chuyên khoa/review/slot API |
| Chuyên khoa | /specialties, /specialties/:slug | Theme card/ảnh dự phòng SVG, hỗ trợ keyword từ trang chủ, giữ danh sách bác sĩ thật |
| Xác thực | /login, /register, /forgot-password, /reset-password | Bố cục 2 cột desktop, ảnh minh họa, form đồng nhất; giữ auth logic |
| Đặt lịch | /booking/:doctorId, /booking/success/:id | Theme stepper, radio slot, form, thông tin bệnh nhân, xác nhận và trạng thái |
| Tài khoản | /account/profile, /account/change-password, /account/sessions | Sidebar chung, active route, breadcrumb, form/session card |
| Bệnh nhân | /patient; /patient/appointments và /:id; /patient/profile; /patient/reviews và /:id | Workspace mới và theme nghiệp vụ dùng chung |
| Bác sĩ | /doctor; /doctor/appointments và /:id; /doctor/schedules và /:id; /doctor/profile; /doctor/reviews và /:id | Workspace mới và theme nghiệp vụ dùng chung |
| Quản trị | /admin; /admin/users, specialties, doctors, patients, schedules, appointments, reviews và từng /:id; /admin/audit-logs | Sidebar có icon, thu gọn desktop, drawer mobile, dashboard/bảng/modal/form |
| Thông báo | /notifications | Theme danh sách/dropdown, SVG bell; giữ provider/đọc thông báo |
| Chat | /chat, /chat/:conversationId | Header, danh sách, bubble, composer xanh dương; giữ context và SignalR |
| Nội dung hướng dẫn | /huong-dan, /quyen-rieng-tu, /dieu-khoan | Trang thông tin thật cho các link footer; không tự đưa ra cam kết pháp lý |
| Lỗi | /403, route không tồn tại | Nhận theme chung và điều hướng hiện hữu |

Các trang quản lý chi tiết nhận thay đổi thông qua layout/theme chung; không viết lại từng màn hình CRUD. Không tuyên bố đã chạy riêng từng biến thể dữ liệu của tất cả route.

## 3. Component mới/cải tiến
- UI: Icon (SVG nội bộ), Brand, PageHeading, SectionHeading, Drawer (native dialog), SkeletonCards, EmptyState, ErrorState.
- Trang chủ: HomeSearch, ServiceGrid, BookingGuide.
- Điều hướng: Header, Footer, AccountMenu; WorkspaceLayout dùng chung cho Admin/Doctor/Patient/Account.
- DoctorCard, DoctorSection, SpecialtyCard, NotificationBell, ChatUnreadBadge.
- MainLayout có skip target và Suspense cho các trang lazy.
- Không thêm connection SignalR, provider hay package icon/font mới.

## 4. File mới trong lượt redesign
- frontend/src/styles/design-system.css
- frontend/src/styles/public-site.css
- frontend/src/styles/workspace.css
- frontend/src/layouts/WorkspaceLayout.jsx
- frontend/src/components/ui/{Icon,Brand,PageHeading,SectionHeading,Drawer,States}.jsx
- frontend/src/components/layout/AccountMenu.jsx
- frontend/src/components/home/{HomeSearch,ServiceGrid,BookingGuide}.jsx
- frontend/src/components/home/HomeSearch.test.jsx
- frontend/src/pages/public/InformationPage.jsx
- frontend/src/assets/images/bookingcare-hero-original.png
- frontend/src/assets/images/bookingcare-hero.webp
- scripts/Preview-RedesignUI.mjs
- scripts/Research-HealthcareUI.mjs
- docs/UIRedesignReport.md và docs/UIDesignSystem.md
- docs/screenshots/redesign/* (ảnh mock và verification.json)

Ảnh hero tạo bằng skill imagegen, công cụ image_gen tích hợp, không API key riêng. Bản gốc PNG giữ lại; bản WebP dùng trong sản phẩm 1200×800, 47.49 kB (Vite). Ảnh chỉ minh họa, không thay thế avatar bác sĩ thật.
Prompt tạo ảnh: “Use case photorealistic-natural; original premium editorial photo of two friendly Vietnamese medical professionals, woman in her 30s and man in his 40s, white coats and light blue scrubs, bright contemporary clinic, frosted glass and soft daylight. Woman forward holding closed blue clipboard, man behind, waist-up natural pose. Landscape 3:2, grouped right-center, white/light blue/navy palette. No text, logos, labels, watermark, credentials or recognizable real people.”
Không dùng lại ảnh Medpro trong sản phẩm.

## 5. File hiện hữu chỉnh sửa
- frontend/src/main.jsx, routes/AppRoutes.jsx
- frontend/src/layouts/{MainLayout,AuthLayout,AdminLayout,DoctorLayout,PatientLayout,AccountLayout}.jsx
- frontend/src/components/layout/{Header,Footer}.jsx
- frontend/src/components/doctor/{DoctorCard,DoctorSection}.jsx
- frontend/src/components/specialty/SpecialtyCard.jsx
- frontend/src/components/notification/NotificationBell.jsx
- frontend/src/components/chat/ChatUnreadBadge.jsx
- frontend/src/pages/public/{HomePage,DoctorsPage,DoctorDetailPage,SpecialtiesPage}.jsx
- scripts/Preview-{Dashboard,Chat,Appointment,Notification,Audit}UI.mjs: bổ sung ảnh bằng chứng, chẩn đoán overflow; giữ intercept API.
Các thay đổi backend và dashboard giai đoạn 14 trong git status không phải phát sinh từ lượt redesign này.

## 6. Chức năng kiểm thử và giới hạn bằng chứng
- Frontend Vitest: 235/235 trong 28 file; thêm 3 trường hợp tìm kiếm trang chủ (trim/encode, chọn chuyên khoa, từ khóa rỗng).
- Các kiểm thử hồi quy auth, guard, booking, schedule, review, notification, chat, audit, dashboard hiện có đều thuộc lượt test trên.
- Preview-AppointmentUI: guest login-return-to-booking, 3 bước, chỉ 1 create mock, success, patient cards, doctor reject modal và admin list.
- Preview-ChatUI: chuỗi bigint, send một lần, read/mute/archive, không runtime error/tràn ngang.
- Preview-NotificationUI: trung tâm thông báo, badge 99+, Escape dropdown, đánh dấu tất cả đã đọc (mock).
- Preview-ReviewUI: tạo/duyệt/ẩn danh/trả lời/sửa và quay lại Pending (mock).
- Preview-ScheduleUI: batch form, chi tiết slot, admin list, public availability (mock).
- Preview-AuditUI: bigint detail, safe diff, correlation filter, Patient bị guard chuyển /403, không request ghi.
- Preview-DashboardUI: cả 3 vai trò, đổi 7 ngày, bảng số liệu, link lịch hẹn đúng role, không global count cho Doctor/Patient.
- Preview-RedesignUI: 6 trang công khai × 8 viewport, menu Escape; thêm empty/503/offline/404-refresh tại 390 và 1440. Kết quả chi tiết lưu verification.json.

TOÀN BỘ preview chặn API/auth/Hub bằng mock trong Chromium đã có sẵn. Không đăng nhập thật, gửi chat/upload/email/notification hay tạo lịch hẹn thật. Mock không chứng minh live authenticated fullstack, SMTP, SignalR transport, transaction hoặc concurrency SQL Server.
Không chạy launcher E2E hoặc SQL integration; guard giữ nguyên. Các kịch bản SQL writes, lỗi giữ chỗ thực tế, hủy/đổi lịch thật và nhận tin nhắn qua SignalR thật chưa được chạy. Không cài browser/package lớn.

## 7. Build frontend và hiệu năng
npm.cmd run build: PASS. npm.cmd run lint: PASS, không warning sau sửa Date trong render.
Sau lazy-load trang công khai và auth: entry JS 494.44 kB / gzip 142.09 kB; CSS 49.55 kB / gzip 10.85 kB. Không còn cảnh báo chunk >500 kB. Dashboard/Audit/Chat vẫn lazy như trước. Hero WebP 47.49 kB; avatar/ảnh chuyên khoa lazy-loading, có fallback khi ảnh lỗi. CSS hỗ trợ reduced-motion.
Không đo Lighthouse/Core Web Vitals, không tuyên bố đạt điểm hiệu năng cụ thể.

## 8. Backend
Build Release baseline trước sửa UI: PASS, 0 warning/error.
dotnet test backend/BookingCare.Tests --no-build -c Release: PASS 670/670, filter safe mặc định chỉ unit/metadata/DI. 0 skipped trong filter không có nghĩa SQL integration đã chạy.
Backend không chỉnh sửa trong lượt này. Không migrate/reset/drop/seed, không thay connection string. Worker/email vẫn theo cấu hình hiện có, không bật để kiểm tra giao diện. Audit mặc định không bị tắt trong source.

## 9. Responsive và ảnh
57 kiểm tra public/state/menu đã chạy: không overflow/runtime error; empty/error/offline đều hiển thị đúng tại 390/1440.
Viewport công khai: 360, 390, 430, 768, 1024, 1280, 1440, 1920; kiểm tra document overflow và runtime errors.
Dashboard ba vai trò, chat, notification, review, audit và appointment preview: mobile 390 / desktop 1440 theo từng script.
Ảnh trong docs/screenshots/redesign:
home, doctors, doctor, specialties, login, guide, dashboard-Admin/Doctor/Patient, chat, notifications, audit ở 390/1440; booking-390; booking-success-390/1440.
Xem verification.json cho danh sách kiểm tra public; ảnh có dữ liệu synthetic không đại diện dữ liệu đang có trong BookingCareDB.
Không đánh đồng kiểm tra các màn hình đại diện với kiểm tra tất cả bảng/modal ở mọi viewport.

## 10. Lỗi sửa
- Tìm kiếm trang chủ truyền keyword vào API query của danh sách bác sĩ/chuyên khoa.
- Thay nội dung cũ “đặt lịch ở giai đoạn sau” bằng chức năng hiện có.
- Thêm route thật cho hướng dẫn/thông tin footer, có mục anchor câu hỏi.
- Sửa header đăng nhập tràn ngang mobile khi có chat/bell/avatar/menu.
- Sửa ảnh avatar lỗi, thêm fallback và ảnh chuyên khoa SVG.
- Thay emoji chuông bằng SVG; không ảnh hưởng vòng đời provider.
- Sửa ảnh chụp sticky header bằng scroll lên đầu trước khi capture.
- Sửa lint Date-in-render; giảm entry JS dưới 500 kB bằng lazy-load.

## 11. Hạn chế
- Chưa kiểm thử thủ công toàn bộ CRUD bằng tài khoản/dữ liệu thật.
- Chưa kiểm thử screen reader, browser ngoài Chromium, độ tương phản tự động hoặc Lighthouse.
- Trang quyền riêng tư/điều kiện sử dụng là hướng dẫn tính năng, cần đơn vị vận hành rà soát pháp lý trước công khai.
- Nhiều màn hình nghiệp vụ dùng theme/layout chung trên component hiện hữu, không thay logic và quy trình.
- Đã có dữ liệu test/phát triển cũ: không xóa, không tạo DB test thay thế.
- Không có ảnh trước redesign để tuyên bố so sánh screenshot before/after.

## 12. Chức năng Medpro chưa áp dụng
Backend không có mô hình cơ sở y tế/bệnh viện, danh mục địa chỉ/tỉnh thành, khám từ xa, thanh toán online, gói xét nghiệm hoặc hệ thống hỗ trợ hotline thực. Không dựng dữ liệu, số lượt khám, tỷ lệ hài lòng, hotline, logo đối tác hay route giả.
Nếu bổ sung cần yêu cầu nghiệp vụ/API/schema riêng; không tự mở rộng database cho nhiệm vụ UI.

## 13. Chạy và xem
Ứng dụng frontend: http://localhost:5173 ; API: http://localhost:5000 ; Swagger: http://localhost:5000/swagger.
Nếu tiến trình đang chạy, tải lại trang để nhận UI mới, không chạy thêm instance.

Từ root, khi chưa có dịch vụ:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```
Terminal khác:
```powershell
cd frontend
npm.cmd run dev
```
Kiểm tra frontend an toàn:
```powershell
cd frontend
npm.cmd run build
npm.cmd run lint
npm.cmd test
```
Preview cần Vite đang chạy và Chromium đã có: node scripts/Preview-RedesignUI.mjs từ root. Đây là UI mock, không chạy npm test:e2e hoặc các launcher database bị chặn.
