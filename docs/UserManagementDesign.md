> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Thiết kế quản lý người dùng — giai đoạn 5

## Phạm vi và luồng dữ liệu

USER01–USER06: hồ sơ cá nhân, sửa tên/điện thoại, tải/xóa avatar, xem vai trò. USER07–USER23: danh sách/chi tiết, tìm tên/Email/điện thoại, các bộ lọc, sắp xếp, phân trang, sửa thông tin, activate/deactivate/unlock/soft-delete/restore. USER24–USER29: danh mục Role, quan hệ UserRole, gán/thu hồi, kiểm tra quyền và thu hồi phiên.

React → userService/roleService → apiClient (Fetch, Bearer, xử lý 401 có giới hạn) → UsersController/RolesController → IUserService/IRoleService → Repository interfaces → EF Core → SQL Server. Response chỉ gồm DTO. Application không tham chiếu EF hoặc HTTP; Infrastructure triển khai persistence và storage.

UserService quản lý hồ sơ và trạng thái, RoleService quản lý quan hệ Role. UserManagementGuard tập trung kiểm tra actor, tài khoản đích, Admin cuối cùng và lịch hẹn; không đọc HttpContext. ICurrentUserService vẫn là nguồn danh tính hiện tại. IAuthSecurityStore và IUnitOfWork được tái sử dụng, không thay Authentication Module.

## Mapping và validation

UpdateProfileRequest/UpdateUserRequest chỉ có FullName và PhoneNumber. Manual Mapping chỉ ghi hai thuộc tính này; detached update chỉ đánh dấu đúng hai scalar, không ghi PasswordHash/Role/Email/trạng thái từ dữ liệu cũ. Họ tên Unicode bắt buộc, tối đa 100 ký tự, không control character. Điện thoại tùy chọn, tối đa 20 ký tự, số và dấu + ở đầu, khoảng trắng, ngoặc, chấm/gạch nối; không xác minh số điện thoại.

Profile tự xác định UserId qua guard. Admin DTO chi tiết gồm Account (UserListItemDto), số lần đăng nhập sai, lockout, ngày cập nhật/xóa và hai cờ tồn tại hồ sơ. Không trả mật khẩu/token/hồ sơ y tế.

## Query và phân trang

Mở rộng UserQuery hiện có bằng các thuộc tính tùy chọn; giữ tương thích SearchAsync cũ và thêm SearchManagementAsync để trả projection đầy đủ. API nhận keyword và ánh xạ sang Term; không tạo query model thứ hai cùng mục đích.

Keyword tối đa 200 ký tự, tìm FullName/Email/PhoneNumber bằng SQL Contains. Case/accent phụ thuộc collation SQL Server. Lọc RoleId, IsActive, IsLocked, IsDeleted và CreatedAt từ FromDate đến ToDate (UTC, hai đầu bao gồm). IsDeleted mặc định false; true chỉ lấy tài khoản đã xóa. Page mặc định 1/10, giới hạn 100, kiểm tra overflow. Count và page là hai câu SQL nên không phải snapshot dữ liệu bất biến.

SortBy whitelist Id/FullName/Email/CreatedAt/LastLoginAt; ASC/DESC. Mặc định CreatedAt DESC, Id DESC. Mọi trường có tie-break Id cùng chiều. Skip/Take/projection thực hiện ở SQL, không đọc PasswordHash vào danh sách.

## Trạng thái

Ưu tiên hiển thị: Deleted → Inactive → Locked → Active. Cờ độc lập vẫn được trả để lọc. Lockout so sánh UTC; không có cột/enum trạng thái mới.

Deactivate: cấm tự làm, bảo vệ Admin, kiểm tra cả Doctor và Patient có lịch Pending/Confirmed; đặt IsActive=false, thu hồi sessions và reset tokens cùng transaction. Không hủy lịch hẹn hoặc xóa profile.

Delete: cùng kiểm tra trên, đặt IsDeleted=true, IsActive=false, DeletedAt=UTC; giữ email duy nhất, UserRoles, hồ sơ và lịch sử. Đây là xóa mềm, không phải xóa hoàn toàn dữ liệu cá nhân.

Restore chỉ chuyển tài khoản đã xóa về IsDeleted=false, DeletedAt=null, IsActive=false. Activate riêng, không sửa IsEmailVerified, không tự unlock/khôi phục token. Unlock chỉ reset FailedLoginAttempts và LockoutEnd. Các thao tác trạng thái lặp lại có hành vi idempotent khi phù hợp; tài khoản đã xóa phải restore trước khi sửa/activate/unlock.

## Role

Danh mục đọc từ Roles, không API tạo định nghĩa Role. Gán trùng trả 409. Gán Doctor cần Doctor active và chưa xóa; Patient cần Patient active. Không tự tạo profile. Một user có nhiều Role. AssignedAt UTC và AssignedByUserId lấy actor.

Thu hồi cần quan hệ hiện hữu, giữ ít nhất một Role; cấm tự thu hồi Admin. Thu hồi Doctor/Patient kiểm tra lịch hẹn tương ứng. Không xóa profile/lịch sử. Thay Role và thu hồi toàn bộ sessions trong cùng transaction.

## Khóa và transaction

Các thay đổi trạng thái/Role lấy khóa SQL transaction theo thứ tự:
1. sp_getapplock Exclusive, resource BookingCare:Administration.
2. Các khóa BookingCare:Auth:User:{id} của actor và target, distinct, tăng dần.
3. Đọc lại quyền/trạng thái actor sau khi đợi khóa, đọc target tracking.
4. Kiểm tra quy tắc, thực hiện revocation qua AuthSecurityStore cùng DbContext, SaveChanges, Commit.

Auth giai đoạn 4 chỉ giữ một khóa User nên không lấy ngược khóa Administration. Khóa chung cố ý tuần tự hóa quản trị để đơn giản và bảo vệ CountEligibleAdmins. Count chỉ tính Admin active, chưa xóa, không lockout còn hiệu lực. Hai Admin đồng thời khóa/thu hồi quyền lẫn nhau: request sau phải kiểm tra lại actor và bị từ chối.

Không dùng TokenService.LogoutAll tự commit bên trong transaction ngoài. AuthenticationSessionValidator kiểm tra family/user và dựng lại Role từ DB, JWT cũ bị từ chối sau revoke. Request đã xác thực trước commit có thể đang chạy; use case quản trị kiểm tra lại actor trong khóa.

Profile thông thường chỉ SaveChanges với scalar whitelist. Avatar dùng khóa User riêng để tuần tự hóa và phối hợp với auth. Xem FileStorageDesign.md.

## Giới hạn phối hợp

Khóa bảo vệ các thao tác quản trị giai đoạn 5; không đảm bảo luôn có Admin đăng nhập được khi mọi Admin bị lockout do login sai, lỗi SQL hoặc vận hành bên ngoài.

Giai đoạn 9 phải lấy cùng khóa User liên quan theo thứ tự ổn định trước khi kiểm tra eligibility và tạo lịch hẹn. Hiện kiểm tra lịch Pending/Confirmed không thể ngăn một dịch vụ đặt lịch tương lai bỏ qua quy ước khóa đó. Không triển khai Appointment Service ở đây.

Cập nhật Authentication: IsEmailVerified chỉ còn dữ liệu tương thích, không lọc danh sách thông thường, không trạng thái Unverified và không điều kiện eligibility/Admin count. Đăng ký và đăng nhập không cần xác minh Email. Cột DB và giá trị cũ giữ nguyên.

