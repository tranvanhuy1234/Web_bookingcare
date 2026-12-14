# BookingCare UI design system

## Tokens
Bản nâng cấp Premium ngày 12/12/2026: xem [PremiumUIReport.md](PremiumUIReport.md) và [nguồn asset](../ASSET_SOURCES.md).

Design system ở frontend/src/styles/design-system.css, được import sau CSS nghiệp vụ hiện hữu.
| Token | Giá trị | Vai trò |
|---|---|---|
| --primary | #0077B6 | Nút, link, trạng thái active |
| --primary-bright | #009FE3 | Accent, biểu đồ |
| --primary-soft | #E8F6FD | Nền icon, chọn mục |
| --teal | #0B7F75 | Accent y tế |
| --ink | #102A43 | Tiêu đề |
| --muted | #617184 | Mô tả |
| --border | #E2E8F0 | Viền |
| --canvas | #F6F9FC | Nền trang |
| --radius | 16px | Card |

Font: Inter variable self-host trong frontend/src/assets/fonts, SIL OFL 1.1; font-display:swap, có tiếng Việt. Không tải Google Font khi chạy website hoặc thêm dependency.
Input/nút chính 44–46 px; nút thao tác bảng và preset dùng kích thước gọn phù hợp ngữ cảnh; focus-visible có outline; giảm animation theo prefers-reduced-motion. Spacing theo bước 4/8 với các khoảng cách 8/16/24/32/48/64.

## Composition
- public-site.css: header sticky, nav, hero, tìm kiếm, dịch vụ, card, footer, auth và directory.
- workspace.css: sidebar, collapse desktop, mobile Drawer, dashboard, bảng, booking, chat và thông báo.
- WorkspaceLayout tái sử dụng cho 4 khu vực. Route/authorization vẫn do AppRoutes và RoleRoute quản lý.
- Icon SVG nội bộ; không dùng emoji làm hệ icon.
- Drawer dùng native dialog để có focus management/Escape; AccountMenu dùng details với Escape/outside và cleanup listeners.
- SkeletonCards/ErrorState áp dụng directory; trạng thái nghiệp vụ khác giữ component hiện có.
- Dữ liệu bác sĩ/rating/giá/chuyên khoa lấy từ service hiện có; ảnh hero chỉ minh họa.
- Loading trang lazy nằm trong Suspense ở MainLayout, bao phủ cả chat route có conversation ID.

## Quy tắc mở rộng
Không đặt CSS toàn cục header/main để mô tả một component mới; dùng class bc-* hoặc class component. Giữ trạng thái success/warning/error theo ý nghĩa, không đổi toàn bộ xanh lá trạng thái thành xanh dương.
Không đưa dữ liệu synthetic của preview vào frontend service hoặc seed DB. Tham khảo UI redesign report để chạy kiểm thử an toàn.
