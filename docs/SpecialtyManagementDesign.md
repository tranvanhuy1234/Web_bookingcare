> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Thiết kế Specialty Management — giai đoạn 6

## Phạm vi

SPE01–18: Admin list/detail/create/update/soft-delete/restore/activate/deactivate; search Name/Slug, filter, sort, pagination; upload/replace/remove image; tổng số bác sĩ liên kết.
SPE19–23: danh sách/tìm kiếm công khai, chi tiết theo Slug, tối đa8 chuyên khoa trang chủ và số bác sĩ đủ điều kiện công khai.

Không triển khai Doctor/Patient/Schedule/Appointment Service, gán chuyên khoa cho Doctor hoặc đặt lịch. Không đổi schema19 bảng, Entity/Configuration/Enum/index/constraint; không migration.

## Luồng và trách nhiệm

React → specialtyService.js → apiClient → SpecialtiesController/AdminSpecialtiesController → ISpecialtyService/SpecialtyService → ISpecialtyRepository/IFileStorageService → EF/Local Storage → SQL Server/filesystem.

Service kiểm tra quyền và business rules; repository chỉ truy vấn/ghi tracker, không SaveChanges. UoW lưu/commit và quản lý rollback. SlugGenerator thuần túy không database. SpecialtyMappings chỉ gán Name/Description, không Slug/ImageUrl/status. Public/Admin DTO tách trường cần thiết. Reuse UserManagementGuard cho actor Admin active/chưa xóa/chưa lockout, không yêu cầu Email verification.

## Query

Một SpecialtyQueryParams dùng chung phân trang/search/sort; Admin thêm ý nghĩa cho IsActive/IsDeleted. Public luôn áp dụng active/chưa xóa, bỏ qua các cờ Admin từ query. Keyword<=100, Name<=100, Description<=2000, page1/10/max100 và kiểm tra offset overflow.

Public sort Name/DoctorCount, mặc định Name ASC. Admin sort Name/CreatedAt/DoctorCount, mặc định CreatedAt DESC. Id cùng chiều làm tie-break ổn định. Truy vấn Count/Skip/Take/projection thực hiện SQL, không materialize toàn bảng hoặc N+1. Count và items là hai truy vấn nên không bảo đảm snapshot bất biến khi có writer khác. Collation SQL hiện tại quyết định accent/case, không đổi collation.

## Slug

Normalize FormD, bỏ combining marks, chuyển đ/Đ→d/D, lowercase invariant, chuỗi ngoài a-z/0-9 thành một dấu -, trim đầu/cuối, tối đa150. Empty kết quả trả400. Ví dụ “Điều trị đau”→dieu-tri-dau. Slug chỉ sinh khi create; update Name giữ URL cũ.

Create giữ khóa SQL transaction resource BookingCare:Specialties:Catalog trước khi kiểm tra Name/Slug và cấp hậu tố. Tên/Slug đã soft-delete vẫn được giữ theo unique index. Thử tối đa1000 candidate: slug,slug-2,..., cắt base để tổng<=150.

Unique index là hàng rào cuối, kể cả writer SQL ngoài quy ước. UniqueConflictCode chỉ nhận SqlException2601/2627 và đúng index IX_Specialties_Name hoặc IX_Specialties_Slug, trả error code riêng. Không retry SaveChanges sau lỗi: UoW đã abort/clear/invalidate, scope không còn dùng lại được. Khóa catalog ngăn collision của writer giai đoạn6; external collision trả409 để caller tạo request/scope mới. Không retry SQL exception khác hoặc lặp vô hạn.

## DoctorCount

Public DoctorCount và Admin ActiveDoctorCount cùng predicate:
DoctorSpecialty.IsActive; Doctor active/chưa xóa; User active/chưa xóa; tồn tại UserRole Doctor. Count DoctorId distinct. Không yêu cầu IsEmailVerified hoặc loại bác sĩ vì LockoutEnd tạm thời. Admin DoctorCount đếm mọi DoctorId liên kết, kể cả link inactive hoặc Doctor/User inactive/deleted. Chuyên khoa0 bác sĩ vẫn public được.

Correlated COUNT/EXISTS trong projection SQL, không tải graph Doctor/User/password và không gọi count riêng từng specialty. Không đánh đồng số bác sĩ với số lịch còn trống.

## Trạng thái và bảo toàn dữ liệu

Active: IsActive=true,!IsDeleted. Inactive: false,!IsDeleted. Deleted ưu tiên khi IsDeleted=true.
Deactivate/delete bị409 khi còn bác sĩ đủ predicate hoạt động hoặc Appointment Pending/Confirmed theo SpecialtyId.
Delete đặt IsDeleted=true,IsActive=false,DeletedAt=UTC; giữ ImageUrl/file, DoctorSpecialties, Doctor/Appointments/history.
Restore chỉ áp dụng nếu đã xóa, đặt IsDeleted=false,DeletedAt=null,IsActive=false; activate riêng.
Không sửa hoặc thay ảnh trước restore. Activate không tự kích hoạt Doctor/link/User, không tạo lịch.
Các state operation idempotent khi phù hợp; restore trên bản ghi chưa xóa không thay đổi trạng thái hiện tại.

## Transaction và đồng thời

Create: catalog lock. Update: catalog → specialty lock. State/image: specialty lock, resource BookingCare:Specialty:{id}. Các khóa Exclusive, owner Transaction, timeout10s; cần transaction đang hoạt động, auto-release khi commit/rollback. Đọc target tracking sau khóa và recheck Admin.

Hai update tuần tự hóa và đọc lại state; thứ tự lấy khóa quyết định winner, không hứa theo thời điểm click client. Không có optimistic version/RowVersion mới. Upload/remove và soft-delete cùng khóa nên không sửa ảnh trên record đã xóa hoặc dọn file còn được sử dụng. File mới luôn URL ngẫu nhiên, client không gán ImageUrl tùy ý.

Giai đoạn7 khi gán/chuyển link hoặc thay đổi eligibility Doctor/User, và giai đoạn9 khi tạo Appointment, phải lấy cùng khóa Specialty và recheck trạng thái trước commit. Nhiều Specialty lấy tăng dần; nếu thao tác còn cần catalog thì catalog trước Specialty. Cần phối hợp thêm quy ước Administration/User locks hiện có khi triển khai các use case đó. Không tuyên bố cross-module races đã giải quyết khi các writer tương lai chưa tồn tại.

## Ảnh và giới hạn

Reuse IFileStorageService/LocalFileStorageService/SkiaSharp, thêm FileCategory.Specialty do server quyết định. Avatar contract cũ mặc định Avatar, giới hạn512×512 không đổi. Specialty5 MiB, outputPNG<=1200×800, giữ tỷ lệ/không phóng lớn, default20 triệu pixels đầu vào. Không có path do client chọn.

File và SQL không có distributed transaction. Save/rollback xác định thì dọn mới/giữ cũ; commit outcome unknown giữ file để đối soát. Commit thành công cleanup lỗi không giả rollback, giữ URL mới và log an toàn. Soft-delete giữ ảnh để restore. Xem FileStorageDesign.md.

