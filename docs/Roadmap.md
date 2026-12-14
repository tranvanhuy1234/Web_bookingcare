# Lộ trình BookingCare

1. Project Initialization — hoàn thành.
2. Database & Entity Framework Core — hoàn thành; xem Phase2Report.md.
3. Repository Pattern & Unit of Work — hoàn thành; xem Phase3Report.md.
4. Authentication & Authorization — mã nguồn và kiểm chứng local đã hoàn tất; sự cố9 tài khoản giả đã xử lý theo phê duyệt ngày09/12/2026, xem Phase4Incident.md. Xem Phase4Report.md.
5. User Management — hoàn thành mã nguồn và kiểm chứng local; Backend270/270, Frontend34/34, E2E8/8. Xem Phase5Report.md.
6. Specialty Management — hoàn thành mã nguồn và kiểm chứng local; Backend328/328, Frontend43/43, E2E10/10. Xem Phase6Report.md.
7. Doctor & Patient Management — đã hoàn tất triển khai và tài liệu; Debug366/366, Frontend49/49, E2E12/12 từ các lượt trước. Release365/366 còn một SQL timeout, không chạy lại test tạo DB theo yêu cầu người dùng. Xem Phase7Report.md.
8. Schedule Management — đã triển khai mã nguồn 40 chức năng/26 API; kiểm thử an toàn135/135 và frontend66/66. Chưa kiểm chứng các thao tác ghi/concurrency SQL và fullstack với dữ liệu thật; xem Phase8Report.md.
9. Appointment Management — mã nguồn54 chức năng/23API đã triển khai;219unit+20metadata/DI đạt239/239, frontend87/87. Chưa kiểm chứng SQL concurrency/rollback và fullstack ghi; xem Phase9Report.md.
10. Notification Management — đã triển khai mã nguồn32 chức năng/5REST/1Hub/2workers; xem Phase10Report.md. Worker/email mặc địnhOFF; SQL writes, authenticated SignalR, SMTP và fullstack thật chưa kiểm chứng.
11. Review & Rating — mã nguồn50chức năng/20REST đã triển khai; backend425/425 và frontend151/151 trong bộ safe. SQL writes/concurrency/aggregate có dữ liệu và fullstack thật chưa kiểm chứng; xem Phase11Report.md.
12. Chat — đã triển khai mã nguồn50chức năng/18REST/ChatHub; backend524/524, frontend189/189 và build/lint đạt. Chưa kiểm chứng SQL writes/concurrency, SignalR đăng nhập, file IO/security và fullstack thật; PDF/Office phức tạp bị từ chối. Xem Phase12Report.md.
13. Audit Log — đã hoàn thiện mã nguồn50chức năng/haiGETAdmin và giao diện; backend633/633, frontend215/215, build/lint đạt. Chưa kiểm chứng ghi/transaction/identity/concurrency SQL và fullstack thật. Xem Phase13Report.md.
14. Dashboard & Statistics — đã triển khai Dashboard theo3vai trò/3GET, lọc ngày, trạng thái/xu hướng/chuyên khoa/lịch sắp tới; backend670/670, frontend232/232, build/lint đạt. Chưa populatedSQL/authenticated fullstack; xem Phase14Report.md.
15. Testing & Deployment — chưa triển khai đầy đủ production.

Giai đoạn 7 bổ sung quản lý Doctor/Patient, public Doctor và hồ sơ cá nhân. Giữ nguyên 19 bảng và 8 migration; dừng ở giai đoạn 7, không tự sang giai đoạn tiếp theo. Giới hạn kiểm chứng Release được ghi rõ trong Phase7Report.md.

Quy tắc bắt buộc cho giai đoạn 8–15: không tạo DB test, SQL container hoặc backup phục vụ test; giữ nguồn SQL integration/E2E nhưng không chạy. Unit/metadata/DI và build là quy trình mặc định. Xem TestingGuide.md và TestingStrategyReport.md. Giai đoạn 8 chỉ triển khai theo yêu cầu mới; không tự chuyển giai đoạn tiếp theo.
Giai đoạn14 đã được người dùng yêu cầu và thực hiện theo phạm vi trong Phase14Report.md. Đây là điểm dừng hiện tại; các chỉ dẫn dừng ở7–13 trong báo cáo lịch sử không còn mô tả tiến độ hiện tại. Chưa thực hiện giai đoạn15 Testing & Deployment.
