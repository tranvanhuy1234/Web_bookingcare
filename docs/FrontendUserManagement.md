> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Frontend quản lý người dùng

React JavaScript, Fetch, Hooks, Context và Router hiện có. Không thêm package frontend.

## Routes và layout

ProtectedRoute bao /account với AccountLayout: /account/profile, /account/change-password và /account/sessions. RoleRoute Admin bao /admin với AdminLayout dùng Outlet: index dashboard cũ, users và users/:id. Dynamic Route đọc useParams. AdminLayout có sidebar, brand, breadcrumb và nút menu mobile; Header chung của MainLayout vẫn chứa menu tài khoản/avatar/logout. Chỉ kích hoạt Tổng quan và Người dùng, không thêm route giả hoặc thống kê giả.

ProfilePage dùng useUserProfile, ProfileForm controlled và AvatarUploader. Chỉ sửa họ tên, phone; Email/Role chỉ xem. Thành công mới sync tên/phone/avatar vào authRuntime dùng bởi AuthContext, không tự sửa Role. AccountLayout giữ liên kết password/sessions cũ.

## Danh sách và quản trị

ManageUsersPage dùng useUsers, UserFilters, bảng server data và Pagination. Các bộ lọc độc lập; keyword debounce 400ms. Filter/sort/page-size reset page 1, phân trang không trì hoãn. AbortController cleanup trên mỗi query/unmount; kiểm tra aborted trước khi ghi state để tránh response cũ ghi đè. Count, số trang, previous/next từ API. Có loading/empty/error.

UserDetailPage đọc ID từ route, hủy request cũ, trình bày DTO an toàn gồm cờ tồn tại profile; không khám bệnh hoặc nội dung chat.

EditUserModal tái sử dụng ProfileForm, chỉ gửi hai field. ManageRolesModal tải Roles/UserRoles/detail, hiển thị thời điểm/người gán, giải thích thiếu profile, chặn vai trò trùng/role cuối/tự thu hồi Admin trên UI; Backend vẫn quyết định. Thay Role mở ConfirmDialog và cảnh báo thu hồi mọi phiên. Nếu thay quyền chính user hiện tại, clear phiên và yêu cầu đăng nhập lại.

ConfirmDialog dùng native dialog (showModal), focus/modal interaction do trình duyệt quản lý, disable xác nhận/đóng khi đang xử lý; Escape chỉ đóng nếu không busy. Các lỗi 409 giữ hộp thoại và thông báo backend. Delete/deactivate ẩn với chính mình; user deleted chỉ xem/restore.

## API client

userService/roleService gom lời gọi apiClient, không Fetch rải rác. Tái sử dụng Bearer in-memory, refresh single-flight và xử lý 401 từ giai đoạn 4. Không tạo AuthContext hoặc refresh logic mới. AbortSignal truyền cho GET. Multipart dùng FormData, trình duyệt tự đặt boundary; không set JSON Content-Type cho file.

AvatarUploader kiểm tra extension/dung lượng sơ bộ, preview ObjectURL và revoke khi đổi/xóa/unmount; chặn upload trùng. Backend decode/validate mới có giá trị quyết định. URL avatar được resolve về API origin khi VITE_API_BASE_URL là tuyệt đối, Vite proxy /uploads/avatars cho cấu hình cùng origin /api. Không lưu token/file vào LocalStorage.

## Responsive và kiểm thử

Mint/trắng, table có scroll riêng, bộ lọc grid, sidebar thu gọn mobile, nội dung Email dài có wrap. Thử viewport 390×844 bằng Playwright; kiểm tra Header avatar, thay tên, upload/remove và reload. RTL/Vitest kiểm tra form/error, sync bảo toàn roles, ưu tiên status, debounce, filter, pagination, preview cleanup và confirm busy. Các luồng Authentication cũ vẫn được chạy hồi quy.

Không có SignalR; thay đổi quyền/trạng thái ở thiết bị khác được nhận biết ở request được xác thực tiếp theo, không phải push tức thời.

Cập nhật bỏ Email verification: UserStatusBadge dùng Deleted → Inactive → Locked → Active; UserFilters bỏ xác minh Email, Profile/Detail không hiển thị verified/unverified. Các chức năng quản trị và avatar giữ nguyên.

