> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Frontend Doctor & Patient

Giữ React JavaScript/Vite/Fetch/Context/Router; không Axios/Redux/TypeScript hoặc package mới. Reuse apiClient, AuthContext/useAuth, ProtectedRoute/RoleRoute, layouts, Modal/ConfirmDialog/Pagination/useDebounce/PasswordInput.

## Public

/doctors: DoctorFilters search Name, Specialty, fee/experience min/max, sort và server pagination. Catalog dropdown hiện lấy tối đa100 Specialty active; nếu catalog lớn hơn100 có thể truy cập đầy đủ qua trang Specialty và list theo SpecialtyId, cần mở rộng UI catalog search khi có nhu cầu.

/doctors/:id: avatar, Name, qualification, experience, biography plain text, fee, các Specialty/primary. Không Email/phone/private Patient hoặc nút đặt lịch. DoctorAvatar có fallback ảnh lỗi.

/ có DoctorSection tối đa4 hồ sơ từ API. /specialties/:slug thêm DoctorSection paginated theo SpecialtyId, reuse DoctorCard/DoctorList, không viết lại Specialty Management.

## Admin

/admin/doctors, /admin/doctors/:id: list/filter/status, create new/from-user, update chuyên môn, specialties/primary, activate/deactivate/soft-delete/restore. /admin/patients và /admin/patients/:id: list/filter giới tính/age/status, create new/from-user, update profile/activate/deactivate; không xóa Patient.

DoctorFormModal tạo mới3 bước Account → chuyên môn → Specialty/primary, không gửi create trước bước3. Mode existing chỉ UserId, không password; không overwrite User/role cũ. Edit chỉ chuyên môn, không Account/UserId/status. PatientFormModal dùng AccountProfileFields/PatientFields và mode existing tương tự. Metadata gửi một transaction backend, không create từng bước.

ManageDoctorSpecialtiesModal dùng SpecialtyPicker có search/pagination server, theo dõi active/historical link; assign/revoke/primary có confirm và hiển thị lỗi nghiệp vụ. ProfileStateActions reuse cho Doctor/Patient, giữ history và mô tả restore inactive. Dropdown trạng thái ở bảng không phải quyền backend.

Create trả id/userId/roleAdded. Nếu chính User đang dùng được thêm role, clear current memory session và Login; không tự sửa role trong form. Với User khác, phiên cũ sẽ bị từ chối ở API kế tiếp, không SignalR.

## Self service

DoctorLayout /doctor/profile: hồ sơ chỉ đọc, form chỉ Biography, qualification/experience/fee/specialties do Admin quản lý.
PatientLayout /patient/profile: FullName/Email/Phone/Avatar chỉ xem và link User Management; edit DOB/Gender/Address; completion progress từ server, không chặn login.
RoleRoute dùng current roles, backend kiểm tra ownership UserId. Multi-role Doctor/Patient có thể chuyển khu vực mà không mất profile.

## Hooks và trạng thái

doctorService.js/patientService.js gom API, dùng apiClient cũ, không refresh logic riêng hoặc localStorage tokens.
useProfileList chia sẻ query logic cho Public/Admin Doctor và Admin Patient, keyword debounce400ms, filters reset page1, count/page SQL. useProfileDetail dùng request function ổn định, AbortController cleanup/signal check để không stale writes; Self service API được gọi bằng adapter hiện có, không query ID từ client.

Có loading/error/empty, busy/ref chống submit trùng, ObjectURL/avatar theo cơ chế cũ. Name/Biography/Address hiển thị plain JSX, không HTML không kiểm soát. Responsive mint/trắng; table có scroll riêng, profile và Public tested390px.

Kiểm thử RTL6 test mới cho Card/wizard/from-user/fields/filter, E2E2 journey mới cho create, public/privacy/specialty lists, self Biography, chuyển primary, thu hồi link, multi-role/revocation, Patient self/completion và Doctor lifecycle. Xem Phase7Report cho kết quả cuối và giới hạn.

