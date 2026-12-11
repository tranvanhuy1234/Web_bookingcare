> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Báo cáo giai đoạn 7 — Doctor & Patient Management

Đã hoàn tất triển khai backend và frontend trong phạm vi giai đoạn 7. Theo yêu cầu mới nhất của người dùng, không chạy lại kiểm thử cần tạo database riêng. Không dùng database chính thay thế để chạy các test ghi dữ liệu. Một kiểm thử Release trước đó còn timeout; báo cáo không coi lượt này là đạt toàn bộ.

## 1. Backend

Các file mới (đường dẫn tương đối trong backend):

- `BookingCare.API/Controllers/DoctorsController.cs`, `AdminDoctorsController.cs`, `PatientsController.cs`, `AdminPatientsController.cs`; `Models/ProfileQueries.cs`.
- `BookingCare.Application/DTOs/Profiles/ProfileDtos.cs`, `Validators/Profiles/ProfileValidator.cs`, `Mappings/ProfileMappings.cs`.
- `BookingCare.Application/Interfaces/Services/IDoctorService.cs`, `IPatientService.cs`.
- `BookingCare.Application/Services/Profiles/ProfileWorkflow.cs`, `Services/Doctors/DoctorService.cs`, `Services/Patients/PatientService.cs`.
- `BookingCare.Tests/UnitTests/Profiles/ProfileTests.cs`, `IntegrationTests/Profiles/ProfileManagementTests.cs`.

Mở rộng các interface/implementation DoctorRepository và PatientRepository hiện có, `Models/Queries/RepositoryQueries.cs` và Application `DependencyInjection.cs`. Fixture SQL test bổ sung tùy chọn thư mục file test `BOOKINGCARE_TEST_DATA_DIRECTORY` để xử lý thiếu dung lượng; không đổi cấu hình database ứng dụng.

26 API: 17 Doctor (2 public, 2 self-service, 13 Admin) và 9 Patient (2 self-service, 7 Admin). Danh sách endpoint, DTO, query, payload và lỗi tại [DoctorPatientManagementAPI.md](DoctorPatientManagementAPI.md).

DoctorService quản lý tạo mới/từ User, chuyên môn, chuyên khoa/chuyên khoa chính, trạng thái, xóa mềm/khôi phục và tiểu sử cá nhân. PatientService quản lý tạo mới/từ User, ngày sinh/giới tính/địa chỉ, trạng thái và hồ sơ cá nhân. ProfileWorkflow tái sử dụng kiểm tra tài khoản, password hasher, role, thu hồi phiên và Unit of Work.

DTO dùng danh sách trường được phép; không nhận quyền, UserId hoặc trạng thái trong cập nhật hồ sơ. Validation kiểm tra mật khẩu theo Auth hiện có, ngày sinh không tương lai, giới tính hợp lệ, phí không âm và tối đa 2 chữ số thập phân, kinh nghiệm 0–80, chuyên khoa không trùng và primary thuộc danh sách.

Authorization dùng các policy AdminOnly/DoctorOnly/PatientOnly hiện có. Self-service lấy UserId từ identity. Public Doctor dùng DTO riêng, không trả email, điện thoại, token hoặc dữ liệu Patient. Điều kiện hiển thị kiểm tra User, role, Doctor và chuyên khoa chính hợp lệ; không bắt buộc xác minh email.

Tạo User/role/profile/liên kết chuyên khoa trong cùng transaction. Tạo từ User giữ mật khẩu và các role/profile cũ; thêm role sẽ thu hồi phiên trong cùng transaction. Dùng khóa ứng dụng SQL và kiểm tra lại trạng thái trước ghi. Đổi primary bỏ cờ cũ rồi đặt cờ mới qua hai lần Save trong một transaction để tuân thủ unique index. Lỗi rollback toàn bộ.

Ngừng hoạt động/xóa Doctor bị chặn khi còn lịch hẹn Pending/Confirmed hoặc lịch làm việc active từ ngày UTC hiện tại. Không tự hủy lịch. Restore Doctor về inactive. Thu hồi chuyên khoa giữ lịch sử, chặn liên kết được lịch hẹn chưa xử lý tham chiếu và bảo vệ chuyên khoa cuối/primary của Doctor active. Patient không có API xóa.

Thiết kế chi tiết: [DoctorPatientManagementDesign.md](DoctorPatientManagementDesign.md).

## 2. Frontend

Pages mới: `DoctorsPage`, `DoctorDetailPage`, `ManageDoctorsPage`, `AdminDoctorDetailPage`, `ManagePatientsPage`, `AdminPatientDetailPage`, `DoctorProfilePage`, `PatientProfilePage`.

Components mới trong `frontend/src/components/doctor`: `DoctorCard`, `DoctorList`, `DoctorFilters`, `DoctorSection`, `DoctorFields`, `SpecialtyPicker`, `DoctorFormModal`, `ManageDoctorSpecialtiesModal`. Trong `components/patient`: `PatientFields`, `PatientFilters`, `PatientFormModal`. Dùng chung `AccountProfileFields`, `ProfileSummary`, `ProfileStateActions`.

Services: `doctorService.js`, `patientService.js`. Hooks: `useProfileQueries.js` chia sẻ list/detail, debounce, pagination và hủy request. Thêm DoctorLayout/PatientLayout và `profiles.css`; tích hợp routes, Header, Admin sidebar, HomePage và SpecialtyDetailPage, sử dụng apiClient/AuthContext/components có sẵn.

Routes: `/doctors`, `/doctors/:id`, `/admin/doctors`, `/admin/doctors/:id`, `/admin/patients`, `/admin/patients/:id`, `/doctor/profile`, `/patient/profile`.

Doctor tạo mới qua 3 bước, chỉ gửi ở bước cuối. Hỗ trợ tạo từ User hiện có, cập nhật chuyên môn, gán/thu hồi/đổi primary và xác nhận thay đổi trạng thái. Patient có hồ sơ cá nhân và phần trăm hoàn thiện tính từ backend. Loading/error/empty và phân trang được dùng ở các trang danh sách. Không có chức năng đặt lịch ngoài phạm vi.

Chi tiết: [FrontendDoctorPatientManagement.md](FrontendDoctorPatientManagement.md).

## 3. Database

Giữ nguyên 19 bảng nghiệp vụ và 8 migration hiện có. Không thêm bảng/cột, đổi schema, thêm migration, drop/reset database hoặc di chuyển file database chính. Không ghi dữ liệu Phase7 vào BookingCareDB trong quá trình kiểm chứng; kiểm tra trước đó chỉ đọc database chính. Các test ở các lượt trước dùng database riêng, hiện không chạy thêm theo yêu cầu người dùng.

FullName/Email/PhoneNumber/AvatarUrl tiếp tục lấy từ Users. Age và mức hoàn thiện hồ sơ được tính, không lưu cột mới. Các trường Doctor/Patient có sẵn ngoài phạm vi cập nhật được bảo toàn.

## 4. Kiểm chứng

| Hạng mục | Kết quả | Ghi chú |
|---|---|---|
| Backend Release build, lượt hoàn tất | Thành công, 0 warning/0 error | Không chạy test, không kết nối tạo DB |
| Frontend build và lint, lượt hoàn tất | Thành công | Không tạo DB |
| Backend Debug, lượt trước | 366 passed / 0 failed / 0 skipped | 46 case namespace UnitTests; 320 IntegrationTests |
| Backend Release, lượt trước đầu tiên | 275 passed / 91 failed | SQL không tăng được datafile do ổ C thiếu dung lượng |
| Backend Release, lượt trước sau đổi vị trí file DB test | 365 passed / 1 failed / 0 skipped | `ExplicitCommitRequiresSaveAndIsVisibleFromIndependentContext` bị SQL execution timeout; chưa xác nhận lại nguyên nhân bằng rerun |
| Frontend Vitest, lượt trước | 49 passed / 0 failed | 8 file, thêm 6 test Phase7 |
| Playwright toàn bộ, lượt trước | 12 passed / 0 failed | Gồm 2 hành trình Phase7 và 10 hồi quy Auth/User/Specialty |

Thêm 38 case backend so với giai đoạn 6 (10 unit và 28 SQL integration). Bao phủ tạo mới/từ User, rollback, đồng thời, primary, trạng thái, lịch hẹn/lịch làm việc, public privacy, ownership, multi-role, thu hồi phiên, tuổi và completion. Test frontend mới: `src/test/ProfileManagement.test.jsx`; trình duyệt: `e2e/profiles.spec.js`.

Giữ nguyên TRX các lượt trước tại `backend/TestResults/Phase7`, không ghi đè hoặc xóa kết quả lỗi. Chi tiết tại [Phase7Verification.txt](Phase7Verification.txt). Không tuyên bố backend Release đạt 366/366.

## 5. Chạy và kiểm tra thủ công

Từ thư mục gốc, dùng cấu hình SQL/JWT hiện có; không cần chạy migration để sử dụng giai đoạn 7:

```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```

Trong terminal khác:

```powershell
cd frontend
npm.cmd run dev
```

Backend: `http://localhost:5000`, Swagger: `http://localhost:5000/swagger`. Frontend dùng URL Vite in ra (mặc định 5173); giữ nguyên `.env` hiện tại và `VITE_API_BASE_URL=http://localhost:5000/api`. Không ghi đè cấu hình người dùng.

Dùng tài khoản Admin hiện có của người dùng; không tạo Admin hoặc mật khẩu mặc định mới. Tài khoản test trước đó chỉ thuộc môi trường test, không phải tài khoản BookingCareDB.

Các bước kiểm tra thủ công với dữ liệu được người dùng cho phép: tạo Doctor đủ 3 bước; xem public; đổi primary/gán/thu hồi; đăng nhập Doctor sửa tiểu sử; tạo Patient từ cùng User và đăng nhập lại sau khi thêm role; cập nhật ngày sinh/giới tính/địa chỉ và xem completion; thử ngừng hoạt động/xóa/restore Doctor để kiểm tra trạng thái và bảo toàn Patient. Kiểm tra trường hợp bị chặn chỉ khi có dữ liệu lịch sẵn có; không xây dựng module lịch để thử.

## 6. Giới hạn còn lại

Chức năng chính Phase7 đã triển khai. Một test Release còn timeout chưa rerun, theo yêu cầu không tiếp tục tạo DB test; kết quả Debug và E2E trước đó đã đạt như bảng trên.

DoctorFilters đang tải tối đa 100 chuyên khoa active cho dropdown. Catalog lớn hơn 100 có thể truy cập qua trang chuyên khoa và danh sách Doctor theo SpecialtyId; SpecialtyPicker dùng tạo/gán hỗ trợ tìm kiếm và phân trang. Có thể mở rộng dropdown khi cần.

Giai đoạn 8 trở đi chưa triển khai. Các kiểm thử local không xác nhận sẵn sàng production. Giai đoạn 7 được bàn giao mã nguồn/tài liệu với giới hạn xác minh Release nêu rõ.
