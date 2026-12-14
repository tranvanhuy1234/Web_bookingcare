# BookingCare — Premium UI/UX Redesign
Ngày bàn giao: 12/12/2026. Workspace: D:/datlichkhambenh.

## 1. Trang đã nâng cấp
Phần trình bày được nâng cấp trên 52 route trang hiện có. Chi tiết từng route/viewport ở [PremiumUIRouteChecks.csv](PremiumUIRouteChecks.csv), JSON đầy đủ tại [kết quả cuối](screenshots/premium/final-polish/results.json).

| Nhóm | Trang/route |
|---|---|
| Công khai | /, /doctors, /doctors/:id, /specialties, /specialties/:slug |
| Xác thực | /login, /register, /forgot-password, /reset-password |
| Hướng dẫn/thông tin | /huong-dan, /quyen-rieng-tu, /dieu-khoan |
| Lỗi | /403, route không tồn tại |
| Đặt khám | /booking/:doctorId, /booking/success/:id |
| Tài khoản | /account/profile, /account/change-password, /account/sessions |
| Bệnh nhân | /patient, appointments và chi tiết, reviews và chi tiết, profile |
| Bác sĩ | /doctor, appointments và chi tiết, schedules và chi tiết, reviews và chi tiết, profile |
| Quản trị | /admin, users/doctors/patients/specialties/schedules/appointments/reviews và chi tiết, audit-logs |
| Trao đổi | /chat, /chat/:conversationId, /notifications |

Trang chủ có bố cục mới: hero/search/CTA, dịch vụ với các màu pastel, ảnh chuyên khoa, banner chăm sóc dạng ảnh + nội dung, card bác sĩ có hai liên kết, hướng dẫn, lợi ích nền navy, FAQ và footer navy.
Danh sách bác sĩ giữ bộ lọc thật, drawer mobile và phân trang; chi tiết có panel lịch khám cùng anchor để đi từ card đến lịch.
Các dashboard có welcome header, metric card viền nhấn theo nhóm, form lọc, chart/table, sidebar và trạng thái tải đồng nhất.
Các trang CRUD dùng theme/layout dùng chung trên component hiện hữu; không viết lại nghiệp vụ từng trang.
Trang cơ sở y tế không được thêm: backend hiện chưa có module này và nhiệm vụ cấm phát triển nghiệp vụ/API mới.

## 2. Lỗi giao diện đã sửa
- Header khi đăng nhập tràn ngang trên trang booking và tại 360px trong khu vực Patient/Doctor: thu gọn brand, khoảng cách, avatar và icon theo viewport.
- Ảnh xác thực quá cao vì height HTML chi phối: đặt height:auto/aspect-ratio; form trở lại bố cục cân đối.
- Ảnh chuyên khoa kéo dài: chuẩn hóa tỷ lệ và kích thước, giữ nhãn ảnh minh họa.
- Grid ảnh chân dung tự giãn vượt khung/cắt khuôn mặt: dùng track minmax(0,1fr), min-height:0 và object-fit:contain.
- Card bác sĩ khác chiều cao/nút không cùng hàng: tách vùng ảnh, nội dung flex và action grid ở cuối card.
- Phân trang không nhận style chung vì thiếu class: chuẩn hóa Pagination; bố trí riêng trong cột chat hẹp.
- Metadata/ngày/link đánh giá dính sát: tách dòng và khoảng cách.
- Avatar thiếu hoặc tải lỗi: fallback trung tính; không gán ảnh stock thay cho danh tính thật.
- Ảnh chuyên khoa trống: ưu tiên ảnh API, sau đó minh họa local đúng slug có nhãn, cuối cùng icon trung tính.
- Xóa luật global header/main/nav cũ khỏi index.css; chia nền tảng/public/workspace theo nhóm để giảm tác động chéo.
- Thông báo đổi các ký tự trang trí sang SVG đồng nhất.
- Bổ sung favicon BookingCare, focus-visible, reduced-motion, trạng thái chọn slot có dấu kiểm và stepper có số/bước.

## 3. Hình ảnh và font
Ba ảnh WebP tải mới và đã tích hợp:
| File | Dung lượng | Vị trí |
|---|---:|---|
| healthcare-consultation.webp | 56.99 kB | Banner chăm sóc, minh họa Nội khoa |
| specialty-cardiology.webp | 13.31 kB | Minh họa Tim mạch |
| specialty-pediatrics.webp | 27.00 kB | Minh họa Nhi khoa |

Giữ ảnh hero đội ngũ y tế 189.58 kB và ảnh authentication 143.78 kB đã có từ lượt trước.
Font Inter variable chính thức 352.24 kB được self-host, font-display:swap; không thêm package/font từ CDN khi chạy website.
Có alt, kích thước, object-fit, lazy-load ngoài hero và fallback. Hero vẫn tải ưu tiên.
Ảnh nằm tại frontend/src/assets/images/stock; font ở frontend/src/assets/fonts.
Không sửa avatar/imageUrl trong backend hoặc database. Ảnh bác sĩ mẫu được tạo ở lượt trước vẫn lấy từ API; không bổ sung hồ sơ trong lượt này.

## 4. Nguồn và giấy phép
Xem [ASSET_SOURCES.md](../ASSET_SOURCES.md) cho từng URL, tác giả, giấy phép, file local và cách dùng.
Ảnh mới: Los Muertos Crew, kaboompics và CDC trên Pexels. Đã đọc trang từng ảnh và [Pexels License](https://www.pexels.com/license/). Không dùng ảnh để khẳng định người/cơ sở trong ảnh làm việc hay bảo chứng cho BookingCare.
Inter: SIL Open Font License 1.1, lưu cả Inter-LICENSE.txt trong project.
SVG icon/favicon viết trong project. Không sao chép ảnh độc quyền, logo hoặc thông tin doanh nghiệp của website tham chiếu.

## 5. File thay đổi trong lượt Premium
### Foundation và layout
- frontend/index.html; frontend/public/bookingcare-mark.svg
- frontend/src/index.css
- frontend/src/styles/design-system.css
- frontend/src/styles/public-site.css
- frontend/src/styles/workspace.css
- frontend/src/layouts/AuthLayout.jsx

### Trang và component hiện hữu
- pages/public/{HomePage,DoctorDetailPage,SpecialtyDetailPage}.jsx
- pages/errors/{ForbiddenPage,NotFoundPage}.jsx
- pages/admin/UserDetailPage.jsx; pages/chat/ChatPage.jsx
- components/doctor/{DoctorCard,DoctorList}.jsx
- components/specialty/{SpecialtyCard,SpecialtyList}.jsx
- components/appointment/{BookingForm,AppointmentDetail}.jsx
- components/chat/{ConversationList,ChatHeader,MessageComposer}.jsx
- components/notification/NotificationItem.jsx
- components/common/{ProfileSummary,Pagination}.jsx
- components/user/AvatarUploader.jsx
- components/dashboard/DashboardPage.jsx

Các đường dẫn nhóm phía trên thuộc frontend/src.
### File mới
- components/home/{CareBanner,HomeFaq}.jsx
- components/ui/Avatar.jsx
- components/appointment/BookingStepper.jsx
- utils/specialtyIllustrations.js
- test/PremiumPresentation.test.jsx
- test/ProfileManagement.test.jsx và test/SpecialtyManagement.test.jsx: cập nhật kỳ vọng cho link lịch khám và fallback minh họa; giữ các kiểm tra payload/quyền/nghiệp vụ.
- Ba ảnh WebP, font Inter và giấy phép.
- scripts/Preview-PremiumUI.mjs; scripts/Create-PremiumContactSheets.mjs; scripts/Research-PremiumReferences.mjs
- ASSET_SOURCES.md; docs/PremiumUIReport.md; docs/PremiumUIRouteChecks.csv; cập nhật docs/UIDesignSystem.md.
- docs/screenshots/premium: bằng chứng trước/review/sau và nghiên cứu tham chiếu.

Git đã có nhiều thay đổi giai đoạn 13/14 và seed dữ liệu từ trước; danh sách này chỉ mô tả lượt Premium, không nhận toàn bộ git diff là thay đổi UI mới. Không commit/reset/push hoặc thay dependency.

## 6. Component nâng cấp
- Design tokens, Button/Input/Select/Textarea/Checkbox/Radio, form spacing và validation.
- Card, Avatar, ProfileSummary, DoctorCard, SpecialtyCard và ServiceCard.
- Search, Breadcrumb, Pagination, native Drawer/Modal và dropdown.
- BookingStepper, phần tóm tắt bác sĩ, date input, slot radio và trang kết quả.
- Dashboard metric/filter/chart/table và skeleton.
- Chat conversation/avatar/bubble/composer; notification icon/item/dropdown.
- SkeletonCards/EmptyState/ErrorState, trang 403/404, FAQ dùng native details.
- Hover/press/focus và animation ngắn; ưu tiên reduced-motion.

Không tạo thư viện UI mới, không chuyển TypeScript, không đổi Router/Fetch hoặc state nghiệp vụ.

## 7. Responsive và kiểm tra chức năng
Ma trận cuối: 52 route × 9 viewport = **468 kiểm tra**, 0 overflow toàn trang, 0 ảnh lỗi hiển thị, 0 pageerror, 0 redirect sai route.
Viewport: 360, 375, 390, 430, 768, 1024, 1280, 1440, 1920.
Mỗi route được mở với role phù hợp bằng phiên tổng hợp; đổi viewport trên cùng trang để kiểm tra responsive. Không tính route container chỉ chứa Outlet thành một trang độc lập.
Ảnh toàn trang desktop 1440 và mobile 390 cho cả 52 route. Các viewport khác có kết quả tự động; không tuyên bố có screenshot riêng từng trang ở cả 9 viewport.
Bảng rộng cuộn bên trong container; không ép mọi cột vào màn hình nhỏ.

Kiểm tra bổ sung đã chạy:
- Preview-AppointmentUI: trở về booking sau login mock, 3 bước, một create mock, trang thành công, patient card, modal từ chối, admin table.
- Preview-ChatUI: send/read/mute/archive mock, bigint, mobile/desktop không tràn.
- Preview-NotificationUI: badge 99+, dropdown Escape, đọc tất cả mock.
- Preview-DashboardUI: ba role, preset 7 ngày, bảng số liệu và liên kết lịch hẹn đúng role.
- Preview-PremiumUI --interactions: 16 kiểm tra PASS cho FAQ, menu mobile, filter drawer, CTA đến lịch khám, thu gọn sidebar, account dropdown và notification dropdown/Escape của ba vai trò. Không gửi thao tác ghi dữ liệu.
- Preview-RedesignUI: 57 kiểm tra public/menu/empty/503/offline/404-refresh, không lỗi runtime/overflow.
- Vitest: **239/239** trong 29 file. Bốn case mới kiểm tra fallback stock, avatar lỗi, bước hiện tại của booking và link FAQ.
- Unit tests auth/guard/booking/chat/notification hiện có vẫn chạy; không thay logic chúng để hợp thức hóa UI.

Tất cả preview chặn toàn bộ API/auth/Hub bằng mock. JWT tổng hợp chỉ có cấu trúc claims hợp lệ cho client; không là token backend thật. Việc sửa fixture thiếu exp/sid nhằm tránh refresh lặp trong preview; không sửa AuthService/AuthProvider/SignalR.
Phiên bản preview đầu từng trả redirect /account/profile vì token mock không có exp. Đã sửa fixture, bổ sung kiểm tra actualPath và chạy lại; kết quả cuối kiểm tra đúng 52 route thay vì chỉ dựa vào trang có nội dung.

Không chạy SQL integration hoặc E2E launcher bị guard. Không tạo DB test, lịch hẹn, notification, chat hoặc tài khoản để kiểm thử. Mock không chứng minh live authenticated/fullstack/SQL/SMTP/SignalR thật.

## 8. Build frontend
Baseline trước lượt Premium: PASS.
Sau chỉnh sửa cuối:
- npm.cmd run build: PASS.
- npm.cmd run lint: PASS, không warning.
- npm.cmd test: 239/239 PASS.
- Entry JS: 497.94 kB / gzip 143.24 kB, không cảnh báo chunk >500 kB.
- CSS: khoảng 72 kB / gzip 15 kB. Tăng so với trước vì mở rộng theme toàn hệ thống.
- Các trang public/auth/dashboard/audit/chat tiếp tục lazy-load.

Không đo Lighthouse hoặc Core Web Vitals; không cam kết điểm hiệu năng chưa đo.
Backend không thay nên không chạy lại build/test backend trong lượt frontend này. Kết quả 670 backend ở lượt trước là lịch sử, không phải kiểm tra mới.

## 9. Ba vòng visual review và ảnh trước/sau
1. Trước sửa: before-fixed, 104 lượt desktop/mobile; xác nhận hai trường hợp booking bị overflow khi đã đăng nhập. before là lượt ban đầu còn lỗi fixture, không dùng làm kết quả nghiệm thu.
2. Redesign/visual review: review, 104 lượt. Đã quan sát ảnh trang chủ, login, directory, dashboard, booking và contact sheet toàn bộ route. Phát hiện tỷ lệ ảnh, crop chân dung và metadata dính dòng; tiếp tục sửa.
3. Final polish: final-polish, ma trận 468 lượt. Sửa riêng 360px, kiểm tra lại actualPath, ảnh eager/decode trong công cụ chụp, tỉ lệ và fallback. Rerun có mục tiêu cho những trang nhận chỉnh sửa cuối; JSON hợp nhất theo role/path/width.

Bằng chứng chính:
- [Trang chủ trước](screenshots/premium/before-fixed/guest-home-1440.jpg) / [sau desktop](screenshots/premium/final-polish/guest-home-1440.jpg) / [sau mobile](screenshots/premium/final-polish/guest-home-390.jpg).
- [Bác sĩ](screenshots/premium/final-polish/guest-doctors-1440.jpg).
- [Đăng nhập](screenshots/premium/final-polish/guest-login-1440.jpg).
- [Dashboard Admin](screenshots/premium/final-polish/admin-admin-1440.jpg).
- [Hồ sơ tài khoản](screenshots/premium/final-polish/patient-account-profile-1440.jpg).
- [Chat mobile](screenshots/premium/final-polish/patient-chat-1-390.jpg).
- Contact sheet trong review/contact-sheets và final-polish/contact-sheets để xem tổng thể.
Ảnh trước của /account/profile chỉ phản ánh giới hạn fixture phiên ban đầu; không dùng ảnh login đó để giả làm so sánh trước/sau hồ sơ.

Tham chiếu:
- [Medpro](https://medpro.vn/): đã mở/chụp desktop/mobile, nghiên cứu phân cấp tìm kiếm và dịch vụ.
- [Docosan](https://www.docosan.com/): đã mở/chụp, tham khảo nhịp nền navy và nội dung/ảnh.
- [Vinmec](https://www.vinmec.com/): đã mở/chụp, tham khảo ảnh chủ đề và cách tách nhóm điều hướng.
- [Zocdoc](https://www.zocdoc.com/): đọc được nội dung web về tìm kiếm/browse; browser timeout, không có ảnh để đánh giá visual.
- [Practo](https://www.practo.com/): browser trả Access Denied; ảnh chỉ là trang từ chối, không coi đã xem giao diện sản phẩm.
Ảnh website tham chiếu chỉ nằm trong tài liệu, không được import vào frontend.

## 10. Tự đánh giá và hạn chế
Điểm dưới đây là tự đánh giá thiết kế dựa trên ảnh/kiểm tra đã chạy, không phải chứng nhận độc lập hay điểm Lighthouse.

| Tiêu chí | Điểm | Căn cứ và phần chưa đạt tối đa |
|---|---:|---|
| Bố cục/Hierarchy | 14/15 | Bố cục công khai, directory, split auth, dashboard có cấu trúc riêng; một số màn hình CRUD vẫn nhiều trường |
| Màu sắc | 9/10 | Token tập trung, pastel + navy + nền trắng, giữ màu trạng thái; CSS nghiệp vụ cũ vẫn còn một số màu cục bộ |
| Typography | 9/10 | Inter local, clamp, body/form rõ; caption minh họa vẫn nhỏ hơn nội dung chính |
| Hình ảnh | 14/15 | WebP local, license, label, fallback, giữ khuôn mặt; không có bộ ảnh Việt Nam độc quyền |
| Component | 9/10 | Shared avatar/stepper/pagination/empty/error, theme chung; chưa thay toàn bộ CSS nghiệp vụ bằng một library |
| Spacing | 9/10 | Grid, action hàng cuối, form/tables, meta đánh giá; native control khác nhau theo OS |
| Responsive | 14/15 | 468 kiểm tra trên 9 độ rộng, ảnh desktop/mobile; mới chạy Chromium |
| Micro-interaction | 4/5 | Hover/press/focus, dialog/dropdown, reduced-motion; không dùng animation phức tạp |
| Accessibility | 4/5 | Label, native details/dialog, focus, aria, text + màu; chưa audit screen reader đầy đủ |
| Hoàn thiện | 4/5 | Ba vòng sửa, ảnh/routing/tests; chưa có đánh giá từ người dùng thực |
| **Tổng** | **90/100** | Mục tiêu tự đánh giá đạt trong phạm vi UI đã kiểm chứng |

Đã tính tương phản token chính: primary #0077B6 trên trắng ≈4.87:1, teal #0B7F75 trên trắng ≈4.88:1, body #334155 trên trắng ≈10.35:1; footer text #BED0DF trên #102A43 ≈9.26:1. Đây không phải audit tương phản mọi pixel/toàn bộ trạng thái.
Chưa kiểm tra Safari/Firefox, screen reader, high-contrast OS hoặc mọi trạng thái dữ liệu cực dài trên từng form.
Chưa nghiệm thu fullstack có xác thực/SignalR thật hoặc thao tác ghi SQL; không dùng điểm tự đánh giá UI để tuyên bố những việc đó.
Không thêm module bệnh viện, thanh toán, khám từ xa, hotline hoặc số liệu/chứng nhận/đối tác giả.

## 11. Xác nhận phạm vi và cách xem
Chỉ thay frontend, asset và tài liệu/script preview. Không thay backend, schema/data database, API Contract, payload đặt lịch, Auth/Authorization, Hub, repository/UoW hoặc dependency.
Không chạy lại script Add-DemoDoctors.ps1 trong nhiệm vụ này. Ba hồ sơ mẫu hiện có là dữ liệu được cho phép ở lượt trước.
Dữ liệu synthetic chỉ ở script/test, không thay service API thật của sản phẩm.

Website đang phục vụ frontend tại http://localhost:5173. Tải lại trang để nhận giao diện mới.
Nếu Vite chưa chạy: cd frontend rồi npm.cmd run dev.
Chạy lại kiểm tra visual khi Vite đang chạy: node scripts/Preview-PremiumUI.mjs final-polish --all-widths.
Script chỉ dùng Chromium đã có; không dùng launcher E2E, không tạo DB hoặc cài browser/package.
