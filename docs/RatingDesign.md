# Rating, aggregate query và Doctor sorting

Nguồn chính thức: Reviews Published/chưa xóa, liên kết AppointmentCompleted và đúng DoctorId. Không cần Patient còn active để giữ review lịch sử đã công bố ẩn danh. Public API còn kiểm tra Doctor.PublicEligible của giai đoạn7; Doctor nội bộ đọc summary của chính profile, kể cả lịch sử khi profile ngừng hoạt động.

## Summary một query

ReviewRepository.SummaryQuery: Published(doctorId).GroupBy(r=>r.Appointment.DoctorId).Select(new DoctorRatingSummaryDto(...)). SQL Server thực hiện AVG(CAST Rating AS float), COUNT tổng và COUNT có điều kiện1..5; không load toàn bộ review hoặc query5lần. Các count và average trong cùng aggregate statement nên không chắp kết quả từ nhiều trang/thời điểm.

Average double? tránh chia nguyên, null nếu không có group; service trả Empty doctorId với count0 và distribution0. Không lưu vào Doctors/bảng riêng. Phân bố tổng bằng TotalReviews. Ví dụ20x5+6x4+2x3+1x2+1x1=133;30review; AVG4.433333..., UI4,4. Không tính từ trang10reviews, không làm tròn trước sort.

Legacy GetAverageRatingAsync/CountByDoctorIdAsync vẫn giữ cho compatibility; summary mới không gọi hai hàm tách rời để ghép kết quả.

## Doctor projection

DoctorDto public thêm AverageRating nullable và TotalReviews mặc định0, giữ trường cũ. PublicProjection dùng correlated navigation aggregates trong SQL trên Doctor.Appointments.Review. Doctor list/detail đều có hai trường; DoctorCard không gọi summary API riêng từng card.

SearchPublicAsync: Filter PublicEligible/keyword/specialty/fee/experience cũ -> Order -> Skip/Take -> projection DTO. Count và page là hai statement như pagination cũ; không hứa snapshot giữa count/page. Aggregate subquery chạy server, không foreach-query/N+1 hoặc ToList Doctors để sort client.

sortBy=rating: rated trước, average chưa làm tròn theo ASC/DESC, TotalReviews DESC, DoctorId ASC. Doctor không có review luôn cuối cả hai chiều.
sortBy=reviewCount: rated trước, count theo chiều chọn, DoctorId ASC. Không hứa tie theo average cho reviewCount.
Giữ Name/Fee/Experience/CreatedAt; chấp nhận thêm consultationFee/experienceYears aliases theo tên thuộc tính. Whitelist tại ProfileValidator; không SQL string từ input.

Correlated AVG/COUNT có thể được lặp trong SQL cho order/projection; không phát sinh request riêng từng card nhưng cần profile execution plan khi có dữ liệu được phép. Không thêm index/cache/worker/bảng tổng hợp. Bộ index hiện có giữ nguyên.

## Hiển thị và bằng chứng

RatingDisplay chỉ read-only, StarRating nhập nguyên1..5. FormatRating chỉ hiển thị1số lẻ, distribution meter count/total*100, total0=>0%/Chưa có đánh giá, không0sao. CreatedAt là ngày tạo; Review không có PublishedAt.

Unit metadata ToQueryString xác nhận AVG/COUNT/GROUP BY, where eligibility, ORDER BY trước OFFSET/FETCH và connection Closed. Read-only GET Doctor rating/reviewCount ASC/DESC đã chạy trên BookingCareDB, kết quả0Doctor/0Review. Điều đó chứng minh query có thể được server xử lý với tập rỗng; **chưa kiểm chứng đúng average/distribution/tie-break/pagination với dữ liệu có review và concurrency thực tế**. Không tạo dữ liệu để lấy kết quả đẹp.
