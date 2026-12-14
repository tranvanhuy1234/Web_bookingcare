# BookingCare — nguồn tài nguyên giao diện
Cập nhật 12/12/2026. Tất cả đường dẫn local dưới frontend/src/assets trừ khi ghi khác.

## Ảnh sử dụng trong frontend
Đã đọc trang ảnh và giấy phép Pexels: https://www.pexels.com/license/ (12/12/2026). Giấy phép cho phép dùng/biến đổi ảnh trong website; không được ngụ ý người trong ảnh ủng hộ hoặc làm việc cho BookingCare, không bán lại bản gốc như ảnh stock, không dùng làm nhãn hiệu. Các ảnh đều có vai trò minh họa; không cập nhật imageUrl/avatarUrl trong database.

| File local | Nguồn ảnh | Tác giả | Giấy phép | Sử dụng |
|---|---|---|---|---|
| images/stock/doi-ngu-y-te.jpg | https://www.pexels.com/photo/doctors-and-nurses-in-a-hospital-6129507/ | RDNE Stock project | Pexels License | Hero, caption minh họa; file từ lượt trước, giữ nguyên |
| images/stock/bac-si-tu-van.jpg | https://www.pexels.com/photo/5215006/ | Antoni Shkraba | Pexels License | Authentication, có nhãn minh họa; giữ file từ lượt trước |
| images/stock/healthcare-consultation.webp | https://www.pexels.com/photo/a-doctor-checking-a-patient-8460221/ | Los Muertos Crew | Pexels License | Banner chăm sóc và ảnh minh họa Nội tổng quát/Nội khoa khi chưa có ảnh API |
| images/stock/specialty-cardiology.webp | https://www.pexels.com/photo/part-of-a-person-with-a-stethoscope-5207102/ | kaboompics | Pexels License | Minh họa Tim mạch, không phải hình ảnh cơ sở cụ thể |
| images/stock/specialty-pediatrics.webp | https://www.pexels.com/photo/baby-lying-down-on-hospital-bed-getting-a-check-up-3993239/ | CDC | Pexels License trên trang nguồn | Minh họa Nhi khoa |
| images/stock/kham-nhi.jpg | Cùng nguồn CDC 3993239 phía trên | CDC | Pexels License | Bản tải trước, không import vào bundle mới; giữ nguyên |

Ba file WebP mới tải trực tiếp từ CDN chính thức:
- https://images.pexels.com/photos/8460221/pexels-photo-8460221.jpeg?auto=compress&cs=tinysrgb&fm=webp&w=1200&q=82 — 56.992 bytes.
- https://images.pexels.com/photos/5207102/pexels-photo-5207102.jpeg?auto=compress&cs=tinysrgb&fm=webp&w=640&q=82 — 13.314 bytes.
- https://images.pexels.com/photos/3993239/pexels-photo-3993239.jpeg?auto=compress&cs=tinysrgb&fm=webp&w=640&q=82 — 27.008 bytes.

Ảnh chuyên khoa thật từ API luôn được ưu tiên. Minh họa local chỉ dùng khi ảnh chưa có/lỗi và slug phù hợp. Có nhãn “Ảnh minh họa”; nếu cả hai nguồn lỗi, chuyển icon trung tính. Không hardcode tên/số bác sĩ để thay API.
Ưu tiên bối cảnh châu Á khi lựa chọn; bộ ảnh tải được là stock y tế đa dạng, không khẳng định là người Việt Nam hoặc bác sĩ của BookingCare.
Không lấy ảnh độc quyền hoặc logo từ Medpro/Docosan/Zocdoc/Practo/Vinmec.

## Font
- fonts/InterVariable.woff2: https://raw.githubusercontent.com/rsms/inter/master/docs/font-files/InterVariable.woff2
- Tác giả: Rasmus Andersson và các tác giả Inter.
- SIL Open Font License 1.1: https://github.com/rsms/inter/blob/master/LICENSE.txt
- Bản giấy phép local: fonts/Inter-LICENSE.txt.
- Self-host, font-display:swap, variable 100–900, có tiếng Việt. Không tải Google Fonts khi người dùng mở website.

## SVG và ảnh tạo trước
- frontend/public/bookingcare-mark.svg và components/ui/Icon.jsx: SVG viết trong project, không lấy từ website tham chiếu.
- images/bookingcare-hero.webp và bookingcare-hero-original.png: ảnh tạo bằng công cụ image_gen trong lượt redesign trước; giữ làm fallback ảnh minh họa. Không coi đây là ảnh chụp bác sĩ thật.
- Ảnh avatar mẫu ở backend/wwwroot từ lượt seed được cho phép trước nhiệm vụ này: nguồn ở image/DEMO-DOCTORS-SOURCES.md. Lượt Premium UI không thay các file đó hoặc dữ liệu hồ sơ.
