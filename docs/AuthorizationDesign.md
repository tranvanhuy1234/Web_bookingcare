# Authorization — trạng thái hiện hành

## Danh tính và role

RoleNames định nghĩa Admin/Doctor/Patient, nhưng Roles/UserRoles trong DB là nguồn chính thức. Không thay bảng bằng enum. JWT chứa nhiều role; AuthenticationSessionValidator xây lại ClaimsPrincipal từ role hiện tại sau khi kiểm tra user/family. Thu hồi role trong DB có hiệu lực với request xác thực tiếp theo dù JWT cũ còn role đó.

ICurrentUserService ở Application, CurrentUserService ở API đọc sub/sid/role từ principal đã xác thực; không lấy UserId tùy ý từ body/header tự tạo. Application service không truy cập HttpContext.

## Policy backend

- AdminOnly: Admin.
- DoctorOnly: Doctor.
- PatientOnly: Patient.
- DoctorOrAdmin: một trong hai.

Fallback policy yêu cầu authenticated; HealthController và các auth action công khai có AllowAnonymous rõ ràng. /me yêu cầu authenticated với phiên hợp lệ, không policy VerifiedUser. Policy không tự cấp Admin mọi quyền dữ liệu nhạy cảm.

Không thêm controller nghiệp vụ để minh họa policy. Integration test nạp PolicyProbeController chỉ trong test host; production API không có /tests/policy. Test kiểm tra Patient/Doctor/Admin, nhiều role và JWT có role đã bị xóa.

## Ownership/resource foundation

TokenService.RevokeSessionAsync lấy userId từ ICurrentUserService, truy vấn family theo cả UserId và TokenFamilyId. Không có hoặc không sở hữu trả404 chung. Người dùng không thể thu hồi phiên người khác; Admin cũng không tự bypass.

Đây là nền tảng resource ownership đã áp dụng cho sessions. Chưa tạo handler cho Appointment/Chat/Review/DoctorSchedule chưa có nghiệp vụ.

Logout dùng current JWT hoặc refresh cookie chứng minh possession, không nhận userId/sessionId tùy ý từ body. Reset xác minh token đúng UserId; change password chỉ current identity.

## Frontend

ProtectedRoute chờ khôi phục rồi mới redirect. PublicRoute chỉ giới hạn login/register; reset vẫn public. RoleRoute kiểm tra any granted role, thiếu quyền tới /403. Nhiều role ưu tiên Admin → Doctor → Patient và dashboard có link chuyển khu vực được cấp.

Route chỉ điều khiển UI, không thay backend authorization. URL redirect không lấy từ query bên ngoài. Backend403 không tự refresh hoặc nâng quyền; 401 challenge mới đủ điều kiện thử refresh một lần.

## Thu hồi và giới hạn

Mọi protected request kiểm tra DB: inactive/deleted/locked/family revoked/expired đều fail closed. Role cập nhật từ DB; JWT chữ ký hợp lệ chưa đủ. Không dùng Redis/cache trạng thái phiên. Việc xác thực đã bắt đầu trước khi một revocation commit có thể hoàn tất; nghiệp vụ tương lai cần kiểm tra điều kiện nhạy cảm trong transaction của use case.

Giai đoạn5 đã có16 API User/Role, service kiểm tra lại actor và global SQL lock bảo vệ Admin cuối; không yêu cầu IsEmailVerified khi đếm Admin. Admin bootstrap chỉ chạy bằng cờ chủ động, không upgrade account đã tồn tại.

Email chưa xác minh không phải bằng chứng danh tính hoặc quyền sở hữu hộp thư. Không còn claim email_verified=true được tự gán khi xác thực phiên. Role/ownership, khóa tài khoản và session revocation vẫn bắt buộc.
