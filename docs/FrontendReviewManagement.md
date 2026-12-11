# Frontend Review & Rating

Giữ React/JS/Vite/Fetch/Context/Router và dependency hiện có. Không thư viện sao, Redux/Axios/TypeScript. CSS reviews.css xanh ngọc/trắng, sao vàng; textarea/plain text không dangerouslySetInnerHTML.

## Thành phần sử dụng

StarRating controlled native radio1..5, nhãn mức hài lòng, keyboard/mobile, khởi tạo null không tự5sao. Chọn sao không gửi API. RatingDisplay read-only; RatingSummary/RatingDistribution lấy summary chính thức, không tính theo trang.

ReviewForm: doctor/specialty/completed appointment ở Create modal, optional comment2000, counter, cảnh báo PHI, requiredrating, lock chống submit lặp/busy/backend error. CreateReviewModal gửi AppointmentId, hiển thị chờ kiểm duyệt hoặc giữHidden khi restore. EditReviewModal tái dùng form, cảnh báo mất reply/Published->Pending, Rejected lý do, Hidden không có form thường.

ReviewCard/List/Table/StatusBadge/ReviewReply phân biệt status bằng văn bản; Patient thấy Doctor/avatar, Doctor/Public reviewer ẩn danh. Public card không avatar bệnh nhân. ReplyForm required2000/counter/privacy, chỉ Create báo notification. ReviewModerationModal hiển thị nội dung/score/reply/version đang xem, reason500 cho Reject/Hide, xác nhận hậu quả, không tự approve lại khi409.

## Portal và route

| Route | Layout/role |
|---|---|
| /patient/reviews, /patient/reviews/:id | PatientLayout/Patient |
| /doctor/reviews, /doctor/reviews/:id | DoctorLayout/Doctor |
| /admin/reviews, /admin/reviews/:id | AdminLayout/Admin |

Sáu page wrapper tái dùng ReviewListPage/ReviewDetailPage, detail keyed theo id. Sidebar/nav có Đánh giá, không mở Chat. Public DoctorDetail có DoctorReviewsSection, RatingSummary/distribution/filter/list/page. DoctorCard dùng average/total từ listDTO, không query/card. DoctorFilters thêm rating/reviewCount, giữ specialty/keyword/fee/experience và reset page khi đổi sort.

PatientAppointmentDetailPage dùng AppointmentDetail chung; chỉ rolePatient và Completed mới mount AppointmentReviewPanel, không gọi eligibility cho từng item danh sách. Eligibility quyết định create/view/restore; sau POST reload, chưa coi Pending là published.

## Hooks và Fetch

reviewService.js tập trung20REST: read AbortSignal, privateauth/publicnoauth, writes retryOn401=false, DELETE X-Expected-Version. useReviewQueries tái dùng useProfileList/useProfileDetail cho list(role), public list, detail, eligibility, summary. Không file/hook rỗng chỉ để đủ tên useMy/useDoctor/useAdmin.

Filter/sort/date/page server-side; keyword debounce400ms. Cleanup AbortController chặn response cũ, StrictMode hủy lượt bỏ. AuthProvider/NotificationProvider hiện có remount app theo User+sid nên review private state không tái dùng giữa tài khoản. Detail write guard ngăn điều hướng từ response khi unmount. Loading/error/empty rõ ràng.

409: đóng dialog, thông báo cần xem lại, reload latest; không gửi lại quyết định với token mới. Doctor404 sau khi review mất published không tiếp tục hiện cached nội dung; hiển thị thông báo/link danh sách. HTTP/network chưa biết kết quả không tự retry write. Sau sửa/kiểm duyệt UI lấy state chính thức, không optimistic published/rating.

## Notification routing

Mở rộng helper cũ: Review.Patient/Doctor/Admin + ReferenceId positive int-string -> đúng portal có role tương ứng. Không lấy role ưu tiên cao nhất, không đi URL trong Content. Doctor/Patient nhiều role vẫn đi reference sự kiện. Resource không còn accessible được REST/route guard xử lý. Không ReviewHub/Context mới; nhận tín hiệu NotificationHub cũ, không review payload riêng tư qua SignalR. Historical notification có thể trả404 khi review đã hidden/deleted.

## Kiểm chứng

Unit/component/API mock kiểm tra star/rating/form/privacy/status/modal/reply/list/filter/StrictMode/headers/routing/card/sorting. Preview-ReviewUI.mjs dùng Chromium đã có, mock mọi /api,/hubs và auth; đi create->approve->publicanonymous->reply->editPending/resetreply, viewport390/1440 không overflow/runtime error. Đây là UI-only, không SQL/SMTP/authenticatedSignalR/fullstack thật.
