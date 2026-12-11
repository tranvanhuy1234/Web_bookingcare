# Báo cáo giai đoạn 9 — Appointment Management

Ngày bàn giao:10/12/2026. Chỉ triển khai Appointment Management; chưa chuyển giai đoạn10.

## A. Tổng quan và mức độ hoàn thành

Đã triển khai mã nguồn cho54 chức năng APT01–APT54 và23 endpoint, gồm booking Patient, quản lý lịch Patient/Doctor/Admin, state machine, fee snapshot, cancel/reschedule, history và giao diện ba portal.

Phân biệt bốn mức:
1. **Mã nguồn:** đã có đầy đủ các luồng trong phạm vi. Ma trận54 chức năng ở AppointmentManagementDesign.md.
2. **Unit/UI tests:** backend239/239 kiểm thử an toàn, trong đó219unit và20metadata/DI; frontend87/87.
3. **SQL:** đã kiểm tra metadata/source và kết nối đọc, chưa kiểm chứng các thao tác ghi/concurrent requests/rollback trên SQL Server.
4. **Fullstack:** Swagger/GET không ghi đã kiểm tra; browser preview dùng mọi API mock đã kiểm tra. Chưa thực hiện các luồng ghi fullstack bằng dữ liệu thật được người dùng cho phép.

Không khẳng định đã chống đặt trùng tuyệt đối hoặc production-ready từ mock. Các phần chưa kiểm chứng ở J. Không có module Notification, Payment, Review, Medical Records hoặc đặt lịch hộ.

## B. Cấu trúc mã nguồn

File mới, tương đối từ backend/:
```text
BookingCare.Application/
  Options/AppointmentOptions.cs
  DTOs/Appointments/AppointmentDtos.cs
  Models/Queries/AppointmentQueryParams.cs
  Exceptions/AppointmentConflictException.cs
  Interfaces/Common/IAppointmentPolicies.cs
  Interfaces/Persistence/IAppointmentPersistenceErrors.cs
  Interfaces/Services/IAppointmentService.cs
  Common/AppointmentCodeGenerator.cs
  Common/AppointmentRules.cs
  Mappings/AppointmentMappings.cs
  Services/Appointments/
    AppointmentService.cs
    AppointmentAccess.cs
    AppointmentBookingValidator.cs
    AppointmentStatusTransitionPolicy.cs
BookingCare.Infrastructure/Persistence/AppointmentPersistenceErrors.cs
BookingCare.API/
  Models/AppointmentQueries.cs
  Controllers/PatientAppointmentsController.cs
  Controllers/DoctorAppointmentsController.cs
  Controllers/AdminAppointmentsController.cs
BookingCare.Tests/UnitTests/Appointments/
  AppointmentHarness.cs
  AppointmentPolicyTests.cs
  AppointmentServiceTests.cs
  AppointmentPersistenceMetadataTests.cs
```
File backend sửa: IAppointmentRepository/IAppointmentStatusHistoryRepository/IPatientRepository và implementation tương ứng; Common/ScheduleRules.cs bổ sung ScheduleClock.ToUtc; Application/Infrastructure DependencyInjection; API Program.cs/appsettings.json/ExceptionMiddleware.cs.

Frontend mới trong src/:
```text
services/appointmentService.js
constants/appointmentStatus.js
hooks/useAppointments.js
hooks/useBooking.js
utils/bookingReturnUrl.js
components/appointment/
  BookingForm.jsx
  AppointmentCard.jsx
  AppointmentTimeline.jsx
  AppointmentActions.jsx
  AppointmentDetail.jsx
  AppointmentListPage.jsx
pages/patient/
  BookingPage.jsx
  BookingSuccessPage.jsx
  MyAppointmentsPage.jsx
  PatientAppointmentDetailPage.jsx
pages/doctor/
  DoctorAppointmentsPage.jsx
  DoctorAppointmentDetailPage.jsx
pages/admin/
  ManageAppointmentsPage.jsx
  AdminAppointmentDetailPage.jsx
appointments.css
test/AppointmentManagement.test.jsx
test/AppointmentApi.test.js
```
Frontend sửa các routes/layouts/main, DoctorDetailPage/DoctorAvailability, CatalogSelect, Login/Register, Account/Patient profile return links và dateUtils. Script mới scripts/Preview-AppointmentUI.mjs. Tài liệu mới Design/API/Frontend/Report/Verification; cập nhật các tài liệu chung.

Không thêm project hoặc package NuGet/npm; dùng framework và node_modules hiện có. Workspace không là Git repository, không init/reset/commit/push.

## C. Backend

AppointmentService dùng repositories/UoW và các abstraction; không DbContext/EF/HttpContext. BookingValidator kiểm tra profile, quan hệ, thời gian, occupancy, overlap và giá sau khi có khóa. CodeGenerator thuần crypto. TransitionPolicy thuần state machine. AppointmentAccess chia sẻ quyền và transaction. AppointmentMappings nhận scalar snapshot, actor và thời gian để tạo DTO và flags.

Repository mới chỉ là phương thức mở rộng trong repository cũ: workflow aggregate, scalar detail/list projection, occupancy có exclude, code check, OriginalValue và lock. History repository tiếp tục append-only, thêm timeline projection/phân trang; không Update/Delete. Query lists thực hiện filter/sort/page trên SQL, không tải toàn bộ rồi lọc ở React, không N+1 khi đọc names.

DTO request whitelist key nghiệp vụ, không PatientId/Status/Code/fee chính thức/audit trong create. ExpectedConsultationFee JSON bắt buộc kể cả0. RowVersion Base64 8byte. AppointmentConflictException đưa currentConsultationFee/missingFields có kiểm soát vào ProblemDetails; không đổi các lỗi cũ sang lỗi Appointment.

DI giữ scoped service/UoW/repository, singleton generator/policy/options. Options ValidateOnStart, không singleton phụ thuộc scoped hoặc BuildServiceProvider.

## D. Nghiệp vụ bằng ví dụ

- Patient chọn Doctor20/Specialty1/Slot41 với expected fee200000: backend xác định Patient từ identity, revalidate dưới khóa, lấy Doctor fee thực tế, tạo Pending+history đầu tiên, trả code và detail.
- Nếu Doctor đổi fee250000 trước khi lưu:409 CONSULTATION_FEE_CHANGED kèm giá mới, chưa tạo lịch, UI yêu cầu xác nhận lại.
- Doctor confirm Pending trước Start:Confirmed+ConfirmedAt+history; vẫn giữ fee200000 dù Doctor hiện tại có giá khác.
- Doctor reject Pending, kể cả quá giờ:Rejected và lý do trong history, không ghi CancelledAt/CancellationReason.
- Patient cancel Pending/Confirmed tại đúng mốc còn2giờ:được phép. Dưới2giờ bị từ chối. Doctor/Admin có thể xử lý Pending tồn đọng; Confirmed đã bắt đầu không hủy.
- Reschedule Confirmed sang slot khác cùng Doctor:Old→Rescheduled, giữ nguyên slot/fee/reason/code; New→Pending, code mới, fee hiện hành, RescheduledFromId, reason khám cũ. Lý do đổi ở history. Cả hai lịch và histories cùng transaction.
- Complete/NoShow chỉ Confirmed khi đã đến EndTime; Complete ghi CompletedAt, NoShow dùng ChangedAt history. Không tự động xử lý quá giờ.
- Occupancy tính từ status; không đặt IsBlocked=true khi booking. Cancelled/Rejected/Rescheduled giải phóng khả năng chiếm chỗ nhưng lịch sử vẫn ngăn xóa TimeSlot.

Profile booking cần name, phone9..15 chữ số có thể+, DOB không tương lai, Gender hợp lệ (0 được chấp nhận), User/profile active và rolePatient. Không yêu cầu avatar/address/completion100%/email verification.

## E. State machine

Pending→Confirmed,Rejected,Cancelled.
Confirmed→Completed,Cancelled,NoShow,Rescheduled.
Completed/Cancelled/Rejected/NoShow/Rescheduled là kết thúc.

Policy kiểm tra đủ49 cặp trạng thái trong unit tests. Service còn kiểm tra endpoint actor, ownership, thời gian, version và tài nguyên. Không có API status tùy ý, không Admin override state machine. Doctor không reschedule, Patient không confirm. User nhiều role chỉ dùng quyền tương ứng endpoint.

## F. Transaction và concurrency

Thứ tự khóa: Administration→Doctor→Patient→primary+selectedSpecialty tăng dần→old/newSchedule tăng dần→Appointment nếu có→actor/PatientUser/DoctorUser tăng dần. Dùng transaction-scoped SQL app locks hiện có, thêm Appointment resource, không khóa trong bộ nhớ hoặc bảng lock mới.

Global Administration đồng bộ với writes module5–8; Patient lock bảo vệ overlap giữa hai Doctor; Specialty/Schedule locks phối hợp retire/block/delete/deactivate. Re-read và validate sau khóa. Schedule lock bao phủ các slot, không cần row slot-lock riêng. Touch parent schedule để occupancy đổi làm RowVersion/count snapshot thay đổi.

Client token được so và đặt EF OriginalValue, không dùng token current thay client. Một transaction/UoW/DbContext, một Save và Commit mỗi mutation. History nằm cùng transaction. Reschedule không commit giữa thay old và thêm new; target khác old slot, không update TimeSlotId trực tiếp.

Unique indexes là lớp cuối. Infrastructure phân biệt code/slot/replacement conflicts, concurrency/FK và deadlock/timeout. Không biến mọi exception thành “slot hết”. Code preflight tối đa5 lần trước Add; collision SQL trả409 riêng, không retry Save trong scope đã lỗi hoặc commit chưa rõ kết quả.

UoW cũ rollback/invalidate scope. Access rollback CancellationToken.None và giữ lỗi gốc nếu cleanup cũng lỗi. Không chạy repositories song song trên một context.

**Chưa kiểm chứng SQL thực tế:** hai Patient cùng slot, cùng Patient hai slot trùng giờ, booking-vs-block/deactivate/delete/role/user/fee, hai confirm/cancel/reschedule đồng thời, SQL rollback/history atomicity và FK/unique violations. Unit fake và tracker chỉ kiểm tra logic/điều phối, không chứng minh race đã được giải quyết thực tế. Writer SQL ngoài quy ước không được applock bảo đảm.

## G. API

23endpoint:Patient6,Doctor8,Admin9. Không public Appointment, DELETE, Admin create hộ, Doctor reschedule, update status tùy ý hoặc history write API. Mỗi ID route có int constraint, mỗi controller có policy và NoStore.

Chi tiết đầy đủ method/path/body/query/response/status/error tại [AppointmentManagementAPI](AppointmentManagementAPI.md). DateOnly yyyy-MM-dd, TimeOnly HH:mm:ss, fee decimal(18,2), status enum0..6 và versionBase64. Doctor/Admin detail chỉ có Patient name/phone/DOB/gender cần thiết; Patient response không có patient object. Fee là snapshot; tên/ảnh là dữ liệu hiện tại.

## H. Frontend

Public DoctorAvailability cho chọn specialty/date/slot và link /booking/:doctorId bằng ID/date. Guest→Login/Register→safe return URL→reload data, không auto-create hoặc auto-grant rolePatient.

Booking ba bước có patient info/reason/review/fee; chỉ submit cuối, ref chống lặp, busy controls. Profile thiếu liên kết trang User/Patient cũ và quay lại. Fee changed hiển thị giá cũ/mới và yêu cầu click mới; lost slot reset selection/reload nhưng giữ reason; network unknown hướng dẫn kiểm tra lịch trước khi đặt lại. Không reason/token trong URL/storage.

Patient/Doctor/Admin dùng shared list/detail/actions/timeline. Patient cards có ảnh Doctor, code, status, fee; Doctor/Admin table có filters/sort/page/today. Modal cancel/reject giữ ý nghĩa riêng, reschedule không đổi Doctor/Specialty, chỉ navigate khi API success. Success page luôn đọc detail từ API, hỗ trợ reload/copycode và trạng thái đã được cập nhật.

useAppointments/useAppointmentDetail/useAppointmentHistory reuse debounce/resetpage/abort hooks. useBooking điều phối chọn/steps/profile/fee/errors. Mọi write retryOn401=false; read vẫn dùng auth refresh hiện có. Không client mới hoặc token storage.

[Xem thiết kế frontend](FrontendAppointmentManagement.md).

## I. SOLID và patterns

SRP:generator sinh mã; policy quyết định transition; validator kiểm tra booking; service điều phối; mappings chuyển snapshot; repository truy vấn/tracker; controller HTTP. DIP:Application phụ thuộc interfaces và TimeProvider, không Infrastructure/EF. ISP:tách booking/code/policy/persistence concerns, không giao diện toàn hệ thống. LSP:repositories cũ giữ methods, History không được cấp Update/Delete. OCP:deadline/prefix qua validated options và state policy tập trung, không phải sửa cả hệ thống.

Repository/UoW/DI/ServiceLayer/DTO/StateMachine/Options được dùng cho nhu cầu cụ thể. Không CQRS/MediatR/payment/notification hoặc package mới.

## J. Kiểm thử cuối và sự cố đã xử lý

| Hạng mục | Kết quả |
|---|---|
| Restore | Thành công, dependencies hiện có |
| Backend Release build |0warning,0error |
| Unit-only |219passed,0failed,0skipped |
| Bộ mặc định an toàn |239passed,0failed,0skipped (219unit+20metadata/DI) |
| Appointment unit mới |104case |
| Frontend Vitest |87passed,0failed,12file;21case mới |
| Frontend build/lint | Thành công, không warning |
| Pending model changes | Không có |
| Protected schema baseline |18file,0thay đổi |
| Swagger runtime |23Appointment actions/22route paths |
| GET thật không ghi | Health200, publicDoctors200, Patient/Doctor/Admin/history không token401 |
| Chromium preview390px, mock tất cả API | Guest return,3steps→1mockcreate,success,Patient cards,Doctor reject/Admin table;0pageerror/detail overflow=false |

TRX trong backend/TestResults/Phase9/phase9-safe.trx và phase9-unit-only.trx. Phase9-unit.trx là lượt focused sớm97case, không thay kết quả cuối.

Hai lỗi tích hợp đã phát hiện bằng browser và sửa: native Next chuyển thành submit ngay trong click khi đổi bước; PublicRoute ghi đè returnTo sau login. Đã thêm key riêng cho nút và whitelist return URL tại cả Login/PublicRoute; preview xác nhận không auto-create và chỉ gửi một mocked request cuối. Một test modal trước đây thao tác khi option chưa load đã được sửa để đợi option thật sẵn sàng. Build harness ban đầu có lỗi cú pháp đã sửa; kết quả cuối như bảng.

SQL integration và E2E ghi cũ không chạy, vẫn giữ guard theo TestingGuide. Chưa login hoặc gọi bất kỳ mutation thật vào BookingCareDB. Không tạo Doctor/Patient/Schedule/Appointment/Admin giả. Fullstack ghi và các tình huống SQL ở F được đánh dấu **Not Run/Not Verified**, không Passed.

## K. Database và dung lượng

Vẫn19bảng,8migration. Appointment/History trước và sau đều0;36database test cũ giữ nguyên, không tạo/xóa. Không bảng/cột/index/constraint/entity/enum/migration mới; FK/unique/RowVersion được đọc đối chiếu, không sửa.

Không Docker/container/image/SQLite/backup/test database. Không dependency hoặc browser mới. Output build/test thông thường bin/obj/dist/TRX được cập nhật, không dọn file/database. Frontend bundle cuối JS399,26kB (gzip115,21kB), CSS12,62kB (gzip3,62kB). Không tự cleanup MDF/LDF hoặc artifacts.

## L. Chạy và kiểm tra thủ công

Backend từ root:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```
Frontend terminal khác:
```powershell
cd frontend
npm.cmd run dev
```
Giữ .env/connection hiện có, backend5000/Swagger và Vite5173. Khởi động lại backend cũ để nạp code mới; host smoke5002 đã dừng. Không chạy migration để dùng phase9.

Dùng tài khoản có sẵn của người dùng, không có mật khẩu mặc định mới. Chỉ chạy các bước ghi bên dưới với dữ liệu được người dùng cho phép:
1.Patient Login→DoctorDetail→Specialty/date/slot→ba bước→Pending/code.
2.Guest chọn slot→Login→return booking; không tự tạo trước xác nhận.
3.Profile thiếu phone/DOB/gender→sửa ở User/Patient→quay lại reload.
4.Doctor Pending→Confirm; Patient xem Confirmed.
5.Doctor Reject có reason→history, slot chỉ trở lại khi đủ availability.
6.Patient Cancel tại>=2giờ, dưới hạn phải từ chối; kiểm tra CancelledAt/history.
7.Patient/Admin Reschedule Confirmed→oldRescheduled/newPending, old fee/slot giữ nguyên.
8.Target slot hết hoặc giá thay đổi→không tạo lịch dở dang; xem lại và xác nhận giá mới.
9.Doctor sau End→Complete hoặcNoShow, không form chẩn đoán.
10.Admin lọc code/Patient/Doctor/Specialty/date/fee, xử lý theo state machine.
11.Patient/Doctor ID của người khác phải404; role khác403 với phiên hợp lệ.
12.Hai client cùng version:clientB token cũ409; không tự retry.
13.Khi có điều kiện được phép, chạy double-slot/patient overlap/booking-vs-block/reschedule failure/history atomicity và ghi rõ kết quả SQL.
Không tự đổi giờ hệ thống hoặc dọn dữ liệu để ép test.

Unit-only an toàn:
```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
```
Bộ mặc định:dotnet test backend/BookingCare.Tests --no-build -c Release. Frontend:npm.cmd test/build/lint. Preview mock:node scripts/Preview-AppointmentUI.mjs, không cài browser mới và không coi là SQL test.

## M. Tích hợp module trước

- ScheduleClock thêm ToUtc để deadline/end boundaries dùng chung zone; giữ các method cũ.
- Occupancy dùng ScheduleRules giai đoạn8; booking chỉ touch parent version, không đổi IsBlocked.
- Repositories cũ được mở rộng, methods trước giữ nguyên; source Domain/config/migrations không đổi.
- PatientRepository thêm booking projection tối thiểu, không sửa nghiệp vụ cập nhật profile.
- ExceptionMiddleware thêm đúng AppointmentConflictException/extensions; case lỗi cũ giữ nguyên.
- DoctorAvailability/DoctorDetail thêm chọn booking; CatalogSelect thêm activeOnly optional, defaulttrue bảo vệ phase8, AdminAppointment filters có thể xem inactive.
- ProtectedRoute/Login/Register/PublicRoute chỉ thêm safe returnTo, không đổi JWT/session/email/auth client logic. Account/Patient profile thêm link quay lại; không thêm form chỉnh profile trùng lặp.
- Routes/layouts/main bổ sung phần đã triển khai, không bật Notification/Review/Chat.

Regression:toàn bộ kiểm thử an toàn trước đây cùng test mới đều đạt; không tuyên bố regressionSQL/E2E ghi đã chạy.

## N. Quyết định kỹ thuật và giới hạn

- Dùng một AppointmentDto theo actor và projection cờ includePatient thay vì ba bản DTO trùng nhau. Patient object bị bỏ khỏi JSON ở Patient endpoint; list không tải reason/phone/DOB.
- History hiển thị identity hiện tại có kiểm soát, không mô tả là snapshot. Chỉ fee được lưu snapshot theo schema.
- Phone booking dùng9..15chữ số và optional+, rõ hơn giới hạn độ dài20 của User edit. Không tự sửa dữ liệu để đạt điều kiện.
- Prefix1..12 chữ hoa/số, suffix8 crypto; ngày code dùng InvariantCulture để không lệch năm ở server culture ngoài Gregorian.
- Retry code chỉ tối đa5 preflight candidate; lỗi unique thực trả409, không cố tái sử dụng UoW đã lỗi.
- Parent touch bảo vệ snapshot collection, không coi parent RowVersion tự theo dõi insert bảng khác.
- Khóa global coarse đổi throughput lấy tương thích quy ước cũ; cần đo/kiểm chứng SQL trước khi tối ưu hoặc nới khóa.
- List History/Upcoming là filter, không status mới hoặc background transition.
- UI text mô tả mặc định2giờ; backend config và kiểm tra lại là thẩm quyền cuối. Không thêm endpointconfig ngoài23đãduyệt.
- Catalog mặc định có thể không hiện soft-deleted profile; lịch sử vẫn đọc được và API có ID filter.
- Chưa kiểm chứng SQL translation của toàn bộ query nâng cao, rollback/unique/deadlock/races hoặc fullstack ghi. Mock/metadata không được dùng để kết luận các phần đó.
- Chưa triển khai giai đoạn10. Notification, email/SMS, payment, review và medical record nằm ngoài scope.
