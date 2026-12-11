> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Frontend Authentication

React JavaScript/Vite/Router/Context, không TypeScript/Redux/Axios. Tận dụng frontend hiện có, thêm các trang auth/account và dashboard placeholder, không module nghiệp vụ.

## Tổ chức

AuthContext.jsx cung cấp AuthProvider; authContextValue.js tách context để Fast Refresh không cảnh báo. useAuth là custom hook. authRuntime giữ token/session/revision chỉ trong memory và thông báo subscriber. authService gọi API, apiClient chỉ phụ thuộc runtime nên không circular import.

AuthService gồm register/login/refresh/logout/logoutAll/forgot/reset/change/me/sessions/revoke. Component không tự Fetch.

## Forms và điều hướng

AuthForm dùng controlled values, useState cho loading/error/success, useRef focus và tránh setState sau unmount. LoginForm/RegisterForm tái sử dụng Input/Button/PasswordInput/ErrorMessage. PasswordInput có nút hiện/ẩn, label tách button để accessibility đúng. Không dropdown role. Xóa password khỏi state sau thành công.

Các route: /, /login, /register, /forgot-password, /reset-password, /account/change-password, /account/sessions, /admin, /doctor, /patient, /403 và wildcard. Profile và User Management dùng layout giai đoạn5; dashboard không có thống kê giả.

Register thành công chuyển /login với notice và Email trong Router State; không đưa password vào Router State, không auto-login. LoginForm điền Email, password trống. Không còn VerifyEmailPage/route/link/resend method. Token password reset vẫn đọc qua useSearchParams và bỏ query khỏi URL; meta referrer=no-referrer và không tài nguyên bên thứ ba trên trang token.

## Fetch và refresh

VITE_API_BASE_URL=/api với Vite proxy tới localhost:5000 là mặc định mẫu. Có thể cấu hình origin cụ thể, CORS credentials và SameSite phải phù hợp.

apiClient tự JSON body, parse ProblemDetails, hỗ trợ204, AbortSignal, phân biệt lỗi mạng(status0), HTTP400/401/403/429. Cookie credentials=include. Mỗi mutation /auth lấy CSRF token kỹ thuật trước, gửi X-CSRF-TOKEN cùng danh tính Bearer tương ứng.

Protected request chỉ retry khi HTTP401 có WWW-Authenticate: Bearer từ authentication middleware; tối đa một lần sau refresh. Public login/refresh lỗi không tự refresh. Không retry mạng không xác định hoặc mọi POST/PATCH/DELETE. 403/429 được hiển thị, không loop.

Single-flight promise dùng chung trong tab. Web Locks serialize thao tác cookie giữa tab, BroadcastChannel chuyển thông tin session/access token trong memory và logout event; không local/session storage hoặc IndexedDB. Khi chờ lock, nếu đã nhận session mới thì tái sử dụng.

Fallback khi không có Web Locks: single-flight trong tab còn hoạt động, nhiều tab có thể gặp strict replay và phải login lại; không tuyên bố phối hợp hoàn hảo. BroadcastChannel không được hỗ trợ thì tab khác phát hiện thu hồi qua API tiếp theo.

## Restore/logout và lỗi mạng

AuthProvider dùng effect khôi phục qua refresh cookie, loading chặn redirect sớm. Abort/ignore subscriber sau unmount. Lỗi401 clear memory; lỗi mạng/server tạm thời không xóa session hiện có, hiện restore error/retry nếu chưa xác định được phiên.

Revision/blocked state ngăn refresh cũ khôi phục sau logout. Logout serialize với cookie refresh khi có Web Locks. LogoutAll kiểm tra me trước khi invalidate state để refresh access đã hết hạn nếu cần. Đổi/reset mật khẩu và revoke current session clear state, yêu cầu login lại.

Nếu logout lỗi mạng, chỉ có thể xóa state local và báo chưa xác nhận logout trên server; không nói phiên server đã bị thu hồi.

## Kiểm thử

Vitest/Testing Library kiểm tra Fetch204/errors/retry/cancellation, single-flight, controlled form, password visibility, validation và route guards. Playwright Chromium kiểm tra frontend/API/SQL Server/SMTP collector thực tế, F5, các tab/thiết bị và responsive.

SMTP collector e2e/smtp-server.mjs chỉ listen127.0.0.1:1025/1026, không deploy hoặc dùng để gửi email Internet. Test host/API E2E bắt buộc database prefix BookingCareDB_Tests_. Register/Login không dùng SMTP; collector hiện chỉ cần cho Password Recovery. Xem AuthenticationRefactorReport.md cho bằng chứng mới.
