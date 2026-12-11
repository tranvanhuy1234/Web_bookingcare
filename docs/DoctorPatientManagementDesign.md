> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Doctor & Patient Management — giai đoạn 7

## Audit và phạm vi

Giữ .NET10, EF10.0.15, React JavaScript/Vite/Fetch, Clean Architecture và19 bảng. Doctor có LicenseNumber/Gender/DateOfBirth ngoài các trường được yêu cầu; giai đoạn7 không mở thêm chức năng chỉnh các trường đó. Qualification100, Biography nvarchar(max), ConsultationFee decimal(18,2). Patient có EmergencyContactName/Phone nhưng không thuộc form giai đoạn này, giữ nguyên. Patient không có soft-delete, không thêm.

Không thiếu trường để thực hiện phạm vi đã duyệt. Không sửa Entity/Configuration/Enum/index/migration. Không có Schedule/Appointment Service hoặc API tạo/hủy lịch. Chỉ đọc dữ liệu lịch hiện có để bảo vệ thay đổi trạng thái.

## Trách nhiệm

DoctorService quản lý chuyên môn, chuyên khoa, trạng thái và self Biography. PatientService quản lý DOB/Gender/Address, trạng thái và self profile. ProfileWorkflow chia sẻ provisioning User/Role/locks/UoW, tái sử dụng RegisterRequestValidator, PasswordHasher, AuthSecurityStore và UserManagementGuard; không reimplement Authentication.

Mở rộng IDoctorRepository/IPatientRepository đang có, giữ methods cũ cho tương thích. Repository query/filter/sort/page/projection ở SQL, không SaveChanges và không IQueryable contract. DTO public Doctor tách khỏi private profile; controller chỉ bind HTTP/conversion/query và gọi interface.

## Tạo tài khoản và hồ sơ

Admin tạo mới: validate Account và Profile, kiểm tra normalized Email, hash bằng cơ chế hiện có, tạo User/UserRole/Profile và DoctorSpecialty trong cùng transaction. Không mật khẩu chung hoặc Email verification. New User active/chưa deleted/IsEmailVerified=false. Patient/Doctor không sao chép FullName/Email/Phone/Avatar khỏi Users.

From-user: User tồn tại/chưa deleted, không tạo tài khoản hoặc thay password, giữ mọi Role/Profile cũ. Có profile kể cả Doctor deleted trả409, Doctor deleted phải Restore. Patient inactive đã tồn tại cần Activate, không insert thêm. Add Role nếu thiếu và revoke toàn bộ sessions trong cùng transaction; role có sẵn không revoke chỉ vì tạo profile. Response gồm Id/UserId/RoleAdded.

From-user với User inactive tạo profile inactive; không tự mở lại tài khoản. Role Doctor/Patient có thể cùng tồn tại. Thay trạng thái profile không xóa User/Role hoặc ảnh hưởng profile còn lại.

## Quy ước khóa

Admin mutation: Begin transaction → BookingCare:Administration → Doctor hoặc Patient lock nếu target đã tồn tại → các Specialty locks tăng dần đối với Doctor → các User locks actor/target tăng dần → recheck actor/target → write/Save/Commit.

Resources mới BookingCare:Doctor:{id}, BookingCare:Patient:{id}; reused Specialty: BookingCare:Specialty:{id}; reused auth User lock. Tất cả Exclusive/Transaction owner/timeout10s, không lock process-local. Doctor create chưa có Id lấy các Specialty locks trước User locks. Global Administration bảo vệ provisioning/from-user và phối hợp User/Role giai đoạn5.

Self update: Doctor/Patient lock → own User lock → recheck current Role/profile → scalar write. Self không lấy global Administration/Specialty vì Biography hoặc DOB/Gender/Address không làm thay đổi eligibility/relations.

Doctor status và specialty assignment dùng cùng Specialty lock với giai đoạn6. Nếu Specialty deactivate trước, assignment recheck và từ chối; nếu assignment Doctor active trước, Specialty guard thấy bác sĩ và từ chối. Doctor relation IDs được đọc sau Doctor lock, union target IDs, khóa tăng dần và đọc tracking lại trước sửa.

Giai đoạn8/9 phải tham gia Doctor/Patient/Specialty/User locks theo cùng thứ tự khi tạo lịch/Appointment và kiểm tra lại trạng thái. Không tuyên bố đã giải quyết writer tương lai hoặc SQL vận hành ngoài quy ước.

## Chuyên khoa và primary

Create Doctor yêu cầu1–100 SpecialtyIds không trùng, tất cả active/chưa deleted và PrimarySpecialtyId thuộc danh sách. Primary tối đa1 active theo filtered unique index hiện có.

Assign link đang active trả409; link inactive được kích hoạt lại, không insert trùng key. Không physical-delete link. Revoke chặn Pending/Confirmed tham chiếu Doctor+Specialty, chặn chuyên khoa cuối của Doctor active. Với Doctor active, phải chuyển primary sang chuyên khoa khác trước khi thu hồi primary hiện tại. Doctor inactive có thể thu hồi primary để quản trị lịch sử.

Đổi primary: kiểm tra link active và Specialty active; hạ các primary cũ rồi Save, đặt primary mới rồi Save/Commit trong cùng transaction. Hai lần Save giải phóng filtered unique index đúng thứ tự nhưng không lộ trạng thái trung gian ngoài transaction. Không thêm cột/version hoặc xóa lịch sử.

## Trạng thái Doctor và Patient

Doctor Activate cần User active/chưa deleted/có Role Doctor, primary link active thuộc Specialty active/chưa deleted. Không dựa vào Email verification; temporary User lockout không thay thế trạng thái chuyên môn cho public Doctor.

Doctor deactivate/delete chặn Appointment Pending/Confirmed hoặc DoctorSchedule.IsActive với WorkDate>=ngày UTC hiện tại. Không tự hủy lịch hoặc xóa Schedule. Lịch quá khứ/inactive không chặn theo chính sách giai đoạn này.

Doctor delete chỉ IsDeleted=true,IsActive=false,DeletedAt UTC; giữ User/Roles/Patient/Profile links/appointments/reviews. Restore kiểm tra User/Role/primary quan hệ hợp lệ, giữ inactive và DeletedAt=null, không khôi phục/kích hoạt lịch. Activate riêng.

Patient deactivate chỉ IsActive=false, chặn Pending/Confirmed; giữ User/Doctor và lịch sử. Activate cần User active/chưa deleted/Role Patient. Không có DELETE Patient API. Profile inactive không được self update/read nghiệp vụ; tài khoản vẫn có thể đăng nhập và dùng role/profile khác nếu đủ điều kiện.

## Public Doctor và privacy

Public list/detail chỉ Doctor active/chưa deleted, User active/chưa deleted/Role Doctor và primary link active thuộc Specialty active/chưa deleted. Điều kiện primary đảm bảo có ít nhất1 chuyên khoa hợp lệ. Public không kiểm tra Email verification hoặc temporary lockout làm điều kiện chuyên môn.

Chỉ DoctorId/FullName/Avatar/Qualification/Experience/Biography/Fee và chuyên khoa công khai. Không Email/Phone/password/token/Patient data. Private DTO dành Admin hoặc chính chủ sau authentication/role check.

Doctor query theo tên/specialty/min-max fee/experience, whitelist sort Name/Fee/Experience/CreatedAt + stable Id, SQL page1/10/max100. Mở rộng DoctorQuery/PatientQuery cũ, không framework phân trang mới. API có query binding model riêng để chuyển HTTP sang Application model.

## Patient age và completion

DOB nullable, không ở tương lai; Gender nullable0/1/2, Address<=500. Age không lưu: tính theo ngày UTC, sinh nhật chưa tới thì giảm1. Leap-day theo cutoff AddYears (29/2 đến1/3 trong năm không nhuận). Age filters dùng cutoff DateOnly tính trước rồi SQL compare DOB; không client filter. Min/max age0–150, unknown DOB bị loại khi filter age.

Completion dựa6 thông tin Name/Email/Phone/DOB/Gender/Address, mỗi trường trọng số bằng nhau, round AwayFromZero ra0/17/33/50/67/83/100. Gender0 vẫn là đã cung cấp. Không column mới và không yêu cầu100% để login.

## Validation và giới hạn

Qualification<=100, experience0–80, fee không âm và nằm decimal(18,2), không chấp nhận hơn2 chữ số lẻ. Biography app cap10000 để giới hạn payload, không thay nvarchar(max). Account dùng password policy15–128/normalization/unique Email có sẵn. Mapping whitelist tránh Role/IsActive/IsDeleted/UserId injection.

Count/page hai query không phải snapshot tuyệt đối. Doctor list projection chứa collection specialties nhưng SQL-shaped, không loop count/query từng doctor, không tải User entity/hash. Không có protected medical record, giá theo chuyên khoa, reviews hoặc booking API mới.

Specialty count giai đoạn6 giữ predicate đã duyệt; public Doctor list bổ sung yêu cầu primary hợp lệ. Hồ sơ quản lý mới có primary từ create. Nếu dữ liệu legacy bị can thiệp ngoài quy tắc, count Specialty và số Doctor public có thể khác; không tự sửa dữ liệu cũ.

