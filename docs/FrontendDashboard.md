# Frontend Dashboard

Các route /admin, /doctor, /patient và role guards giữ nguyên. Thay phần lời chào placeholder bằng ba wrapper lazy-load DashboardPage dùng chung. Không redesign toàn bộ portal. Giữ link đổi mật khẩu, quản lý phiên và chuyển khu vực cho tài khoản nhiều role.

DashboardService gọi đúng ba GET qua apiClient hiện có, role allowlist lowercase và AbortSignal. Không wrapper mới, Axios, chart package hoặc persistent storage.

useDashboard quản lý data/loading/error/filter/revision cục bộ. Apply/refresh abort request cũ; response đến muộn không được ghi state. Account/sid/role đổi thì DashboardSession key đổi, hủy request và xóa metric cũ. Lỗi không hiển thị các số0giả; có retry. Không tự polling hoặc auto mutation.

Filter ngày/group controlled, chỉ request khi Áp dụng; presets7/30/90ngày ưu tiên today của server, fallback client tính ngày Việt Nam. Khoảng từ ngày đến hết ngày, mặc định30ngày. 90ngày nhóm tháng; invalid reversed range chặn ở UI, backend vẫn validate mọi query.

Các vùng:
- Sáu thẻ chỉ số lịch hẹn.
- Khối current counts chỉAdmin, link quản lý.
- Ba biểu đồ thanh: trạng thái, xu hướng, top10specialty.
- Toggle bảng số liệu có label/text đầy đủ và scroll vùng bounded.
- Today total và top5upcoming với link detail đúng role.
- Quick navigation theo role, đổi mật khẩu/phiên và chuyển khu vực.

Biểu đồ CSS/native React, không canvas/image hoặc thư viện lớn. Empty state rõ, chart không bịa dữ liệu mẫu. Labels và count hiển thị dạng text, table alternative cho người không dùng biểu đồ. Responsive desktop/mobile, không tràn viewport; long labels wrap.

Phần chú thích phân biệt WorkDate/current state, Rescheduled records, completion numerator/denominator, partial month và current blocks độc lập filters. Không hiển thị doanh thu khi chưa có payment model.

Tests: DashboardApi/DashboardManagement với mock API/auth kiểm tra role paths/query/cancellation, no global counts in personal role, preset/default date, filters on-submit, error/retry/zero, accessible table, stale response và account switch. Preview-DashboardUI.mjs intercept mọi API/auth/Hub, kiểm tra cả3role ở390/1440px và route links. Không coi mock preview là fullstack thật.
