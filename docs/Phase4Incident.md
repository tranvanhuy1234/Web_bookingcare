# Sự cố test factory — giai đoạn 4

## Sự việc

Trong lần integration test Authentication đầu tiên, WebApplicationFactory chỉ override IConfiguration sau thời điểm AddInfrastructure đã capture connection string. API test host vì vậy dùng BookingCareDB thay vì database test, trong khi context dùng để assert lại trỏ DB test. Kết quả là8 test assertion thất bại và9 tài khoản giả đã được tạo trong database chính.

## Phạm vi đã xác định

UserId: **1, 2, 3, 4, 5, 6, 7, 9, 10**. Đều là địa chỉ random thuộc @example.invalid, FullName Synthetic/Synthetic Auth/Race registration. Có Patient/UserRole Patient tương ứng và refresh token cho những ca login; không gán Admin/Doctor. Không ghi thông tin sức khỏe thật. Một số tài khoản đã được verify hoặc phát sinh failed-login counter theo ca test.

Không xóa/sửa dữ liệu có sẵn để chạy test. Không reset/drop database hoặc thay schema. Sau khi người dùng cho phép ngày09/12/2026, các tài khoản giả đã được vô hiệu hóa và token liên quan được thu hồi; không xóa bản ghi, không phủ nhận ảnh hưởng ban đầu tới database chính.

Bằng chứng chỉ đọc được lưu ở backend/TestResults/Phase4MainDbIncident.txt và các tổng hợp trong Phase4Verification.txt. Không đưa password/token/hash vào tài liệu này.

## Đã khắc phục trong test harness

- Remove và đăng ký lại AppDbContext/options bằng connection test, không chỉ override config.
- Factory kiểm tra prefix trên cấu hình và trên DbContext đã resolve trước khi trả test client.
- API E2E có --require-test-database, từ chối tên không bắt đầu BookingCareDB_Tests_.
- Test sau sửa chạy trên database riêng có guard; không dùng database chính để cleanup.
- Các test và E2E hiện chạy thành công sau sửa; số lượng cụ thể ở Phase4Report.md.

## Xử lý đã thực thi sau khi người dùng cho phép

Người dùng đã cho phép rõ ràng trong hội thoại. Ngày09/12/2026 đã chạy script trong một transaction trên Admin-PC/BookingCareDB: vô hiệu hóa đúng9 UserId giả trên, thu hồi4 refresh token còn chưa bị thu hồi; không có reset token cần thu hồi.

Script: database/Phase4IncidentRemediationReview.sql, có guard kiểm tra đúng9 row fake trước khi update. **Đã chạy thành công.** Không tự chạy lại; nếu nội dung row thay đổi phải review trước.

Xác minh sau commit:9/9 User còn tồn tại và IsActive=0;0 refresh token chưa thu hồi;0 reset token chưa dùng/chưa thu hồi. Giữ nguyên9 Patient profile,9 UserRole và5 refresh-token row;19 bảng nghiệp vụ và8 migration không đổi.

Bằng chứng: [Phase4RemediationVerification.txt](Phase4RemediationVerification.txt). Vẫn cần đánh giá bảo mật/deployment trước production; xử lý sự cố này không thay thế các yêu cầu đó.
