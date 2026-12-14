# Ảnh hồ sơ bác sĩ mẫu

Tạo ngày 12/12/2026 theo yêu cầu trực tiếp của người dùng. Các tên bác sĩ là hư cấu, ảnh là stock; không xác nhận danh tính, bằng cấp hay chuyên khoa của người trong ảnh.

| Hồ sơ mẫu | Chuyên khoa | Ảnh Pexels | File avatar được ứng dụng phục vụ |
|---|---|---|---|
| Bác sĩ An Minh (Mẫu) | Nội tổng quát | [cottonbro studio, 5722163](https://www.pexels.com/photo/a-portrait-of-a-doctor-5722163/) | d0c00000000000000000000000000001.png |
| Bác sĩ Hải Anh (Mẫu) | Tim mạch | [Antoni Shkraba, 5214964](https://www.pexels.com/photo/a-doctor-in-a-white-coat-5214964/) | d0c00000000000000000000000000002.png |
| Bác sĩ Thu An (Mẫu) | Nhi khoa | [Polina Tankilevitch, 5234486](https://www.pexels.com/photo/curly-haired-woman-wearing-face-mask-5234486/) | d0c00000000000000000000000000003.png |

Điều kiện nguồn: https://www.pexels.com/license/

Ảnh tải từ images.pexels.com với tham số w=512&h=512&fit=crop. Bản JPEG gốc giữ lại trong backend/BookingCare.API/wwwroot/uploads/avatars/sample-doctor-pexels-{photoId}.jpg, không được middleware công khai phục vụ. Bản PNG được giải mã/ghi lại pixel bằng System.Drawing, tên 32 ký tự hex đúng quy tắc middleware hiện tại; không thay đổi quy tắc phục vụ file.

Các bản PNG công khai nằm trong backend/BookingCare.API/wwwroot/uploads/avatars, URL /uploads/avatars/{file}.png. Dữ liệu API dùng chính URL này.

Seed bằng scripts/Add-DemoDoctors.ps1 -Apply trên BookingCareDB hiện có: 3 Users, 3 Doctors, 3 DoctorSpecialties, 3 UserRoles, 3 Specialties và 3 AuditLogs trong một transaction. Không tạo database, migration, lịch làm việc, slot, lịch hẹn, review, thông báo hay tin nhắn. Không thay đổi hồ sơ có sẵn. Script chạy lại bỏ qua email mẫu đã có thay vì tạo trùng.

Tài khoản dùng địa chỉ .invalid và mật khẩu ngẫu nhiên được hash theo Identity V3; mật khẩu không được lưu hoặc in ra, nên đây là tài khoản phục vụ hiển thị mẫu, không cung cấp tài khoản đăng nhập. Tên, qualification và biography đều có dấu hiệu DEMO/Mẫu. Mức phí chỉ là số liệu mẫu 200.000/250.000/200.000 đồng; kinh nghiệm 0, không tạo bằng cấp hay giấy phép hành nghề giả.

Đây là tạo dữ liệu được người dùng cho phép, không phải SQL integration test. Kiểm tra sau tạo chỉ dùng GET public và tải avatar; chưa thử đặt lịch hoặc đăng nhập các tài khoản này.
