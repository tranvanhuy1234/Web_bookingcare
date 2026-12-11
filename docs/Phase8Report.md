# Báo cáo giai đoạn 8 — Schedule Management

## A. Phạm vi và trạng thái bàn giao

Đã triển khai mã nguồn cho40 chức năng SCH01–SCH40 và26endpoint chính thức, gồm Doctor, Admin và Public Availability. Chưa triển khai Appointment Management hoặc đặt lịch; không tự chuyển giai đoạn9.

Phân biệt kết quả:
1. Mã nguồn: đầy đủ phạm vi40 chức năng, build thành công.
2. Kiểm thử không database: backend135/135 (115unit +20metadata/DI), frontend66/66.
3. SQL Server: đã đối chiếu metadata/schema bằng đọc; **chưa kiểm chứng thao tác ghi, rollback, concurrency và ràng buộc khi ghi**.
4. Fullstack: Swagger/health/GET an toàn đã kiểm tra; giao diện mô phỏng đã kiểm tra bằng browser có sẵn; **chưa kiểm thử các luồng ghi trên BookingCareDB**.

Không đánh dấu các nội dung3–4 chưa chạy là thành công. Không phát hiện chức năng chính nào còn thiếu trong mã nguồn sau rà soát; còn giới hạn chứng cứ runtime như trên.

## B. Cấu trúc và file

Các file mới ở backend, đường dẫn từ backend/:
- BookingCare.Application/Options/ScheduleOptions.cs.
- BookingCare.Application/DTOs/Schedules/ScheduleDtos.cs.
- BookingCare.Application/Models/Queries/ScheduleQueryParams.cs.
- BookingCare.Application/Common/ScheduleRules.cs, TimeSlotGenerator.cs.
- BookingCare.Application/Interfaces/Common/ITimeSlotGenerator.cs.
- BookingCare.Application/Interfaces/Services/IScheduleService.cs, ITimeSlotService.cs.
- BookingCare.Application/Interfaces/Persistence/ISchedulePersistenceErrors.cs.
- BookingCare.Application/Services/Schedules/ScheduleAccess.cs, ScheduleService.cs, TimeSlotService.cs.
- BookingCare.Application/Mappings/ScheduleMappings.cs.
- BookingCare.Infrastructure/Persistence/SchedulePersistenceErrors.cs.
- BookingCare.API/Models/ScheduleListQuery.cs.
- BookingCare.API/Controllers/DoctorSchedulesController.cs, AdminSchedulesController.cs, PublicSchedulesController.cs.
- BookingCare.Tests/UnitTests/Schedules/ScheduleFakes.cs, TimeSlotGeneratorTests.cs, ScheduleServiceTests.cs, TimeSlotServiceTests.cs, SchedulePersistenceMetadataTests.cs, ScheduleMappingsTests.cs.

File backend mở rộng: IDoctorRepository/IDoctorScheduleRepository/ITimeSlotRepository; DoctorRepository/DoctorScheduleRepository/TimeSlotRepository; Common/AppointmentStates; Application/Infrastructure DependencyInjection; API Program.cs/appsettings.json. Domain, configurations, migration, snapshot và SQL schema giữ nguyên.

Cây frontend mới (đường dẫn trong frontend/src):
```text
services/scheduleService.js
hooks/useSchedules.js, useAvailableSlots.js
utils/dateUtils.js, timeUtils.js
components/schedule/
  ScheduleCalendar.jsx
  ScheduleForm.jsx
  TimeRangeInput.jsx
  TimeSlotPreview.jsx
  CatalogSelect.jsx
  TimeSlotGrid.jsx
  BlockTimeSlotModal.jsx
  ScheduleDetail.jsx
  SchedulePages.jsx
  DoctorAvailability.jsx
pages/doctor/DoctorSchedulesPage.jsx, DoctorScheduleDetailPage.jsx
pages/admin/ManageSchedulesPage.jsx, AdminScheduleDetailPage.jsx
styles/schedules.css
test/ScheduleManagement.test.jsx, ScheduleApi.test.js
```
Frontend mở rộng: routes/AppRoutes.jsx, layouts/DoctorLayout.jsx, AdminLayout.jsx, pages/public/DoctorDetailPage.jsx, main.jsx. Thêm scripts/Preview-ScheduleUI.mjs cho preview có mock toàn bộ API.

Tài liệu mới: ScheduleManagementDesign.md, ScheduleManagementAPI.md, FrontendScheduleManagement.md, báo cáo này và Phase8Verification.txt; cập nhật README/Architecture/BusinessRules/TestingGuide/DevelopmentGuide/Security/Roadmap/AGENTS. Không thêm NuGet/npm package, project, Docker hoặc công cụ browser.

## C. Backend và kiến trúc

ScheduleService quản lý ngày, create/batch/note/status/query. TimeSlotService quản lý thêm/xóa/khóa/mở và batch. TimeSlotGenerator chỉ chia/validate giờ, không I/O. ScheduleAccess chia sẻ current-user/ownership, thứ tự khóa và transaction; không đưa HttpContext vào Application. ScheduleMappings thuần túy chuyển aggregate sang DTO, tính summary/status từ occupiedIDs và thời điểm clinic.

Các repository đang có được mở rộng; query summaries bằng projection/correlated counts/paging SQL, không trả IQueryable ra Application, không gọi SaveChanges. DoctorRepository.PublicEligible dùng lại cho public Doctor và lịch. Purpose-specific DeleteUnused chỉ phục vụ slot chưa có lịch sử sau service guard. ExpectVersion đặt OriginalValue ở Infrastructure, không phụ thuộc EF tại Application.

UnitOfWork hiện có Save/Commit/Rollback, không sửa semantics. ISchedulePersistenceErrors map EF concurrency/SQLunique/FK thành lỗi409 tại boundary dịch vụ. DTO chỉ nhận trường được phép; không mass-assign key/ngày/role/audit/appointment/status slot dẫn xuất.

DI: Schedule/TimeSlotService/ScheduleAccess/ScheduleClock scoped; generator singleton với options singleton; TimeProvider.System hiện có được tái sử dụng. Options bind/ValidateOnStart trong composition root; không service locator, không singleton phụ thuộc scoped.

## D. Nghiệp vụ

- Một ngày: nhận date/ranges, validate ngày/giờ, resolveDoctor từ identity hoặc Admin target, khóa/recheck, từ chối ngày đã có, tạo parent+mọi slot rồi Save/Commit một lần.
- Nhiều ca: sắp xếp các khoảng, mốc00/30,06:00–22:00 mặc định, không qua đêm/không tự làm tròn, nghỉ giữa ca không sinh slot. Ví dụ08:00–11:30 tạo7slot.
- Batch: tối đa31ngày inclusive, chọn các thứ không trùng, phải có ngày; validate mọi ngày/slot và kiểm tra ngày trùng trước AddRange. Một request/một commit, không tự bỏ ngày lỗi.
- Note: tối đa500, chỉ sửa ghi chú kể cả lịch sử; DoctorId/WorkDate bất biến.
- Add: scheduleactive+Doctoreligible+future, versionparent, không overlap bất kỳslot cũ; parent được update để thayversion.
- Delete: slotfuture, thuộc đúng lịch, đúngversion, chưa từng có bất kỳAppointment nào; không xóa parent hoặc dữ liệu liên quan.
- Block/unblock: active/future/notoccupied, đúngversion và lý do<=255 khi khóa. Trùng trạng thái trả409. Batch validate tất cả trước sửa, không commit từngslot.
- Deactivate: chặn Pending/Confirmed, giữslot/blockflags/Appointment. Activate: Doctoreligible, ngày phù hợp, ít nhất1slotfuture; không tự mởblock.
- Public: cùng eligibility Doctor giai đoạn7, scheduleactive, slotfuture/notblocked/notoccupied. Không lộ note/reason/version/Patient.

Chi tiết và ma trận40 chức năng: [ScheduleManagementDesign](ScheduleManagementDesign.md).

## E. API

Doctor/Admin mỗi nhóm12endpoint dùng cùng services, Public2. Danh sách đầy đủ26endpoint cùng request/response/role/query/status/errorcode: [ScheduleManagementAPI](ScheduleManagementAPI.md).

Response detail dùng summary chứa ScheduleDto, kèm note/audit/timeSlots. DateOnly yyyy-MM-dd, TimeOnly HH:mm:ss, enum weekdays0..6. Parent/slot RowVersion Base64 của8byte; DELETE nhận query rowVersion có URLencode. Cập nhật/add/block/status trả snapshot mới; DELETE204 rồi UI tải lại.

## F. Frontend

DoctorPortal có calendar ngày/tuần/tháng, điều hướng/hôm nay/chọn ngày, tạo một ngày/batch, detail và các thao tác slot/status/note. Calendar tải hết page trong khoảng; day/week hiển thị slot thật qua detail, month đánh dấu ngày active/inactive. AdminPortal có bộ lọc tên/Doctor/Specialty/date/status/sort và bảng phân trang; picker tìm kiếm/phân trang từ Doctor/Specialty API hiện có.

Form tạo/batch/add chia sẻ ranges và preview; batch gửi một request. Modal/busy/ref chặn submit trùng, close khi đang ghi bị khóa. TimeSlotGrid dùng màu+nhãn, ngăn chọn booked/expired; confirmation trước delete/unblock/status. 409 giữ nội dung đang sửa, cho tải lại, không retry ghi tự động.

DoctorAvailability được tích hợp sau khi public profile đã load,7ngày mặc định, chọn ngày/chuyển khoảng, loading/error/empty, không booking. Styles mint/trắng, week cuộn ngang trên mobile. scheduleService dùng apiClient/refresh hiện có, chuẩn hóa HH:mm từ input thành HH:mm:ss API.

[FrontendScheduleManagement](FrontendScheduleManagement.md) mô tả hooks, routes, cấu trúc và giới hạn UI.

## G. Transaction/concurrency

Thứ tự khóa: Administration→Doctor→primarySpecialty tăng dần→Schedule nếu có→actor/DoctorUser tăng dần, recheck trạng thái trước ghi. Khóa Administration coarse được giữ để đồng bộ với giai đoạn5–7; khóaSchedule bảo vệ collectionslot. Unique indexes hiện có là hàng rào cuối với writer ngoài quy ước.

RowVersion: kiểm tra Base64/8byte, so với current, rồi đặt EF OriginalValue theo phiên bản client. Touch parent force UPDATE UpdatedAt ở mọi mutation để collection thay đổi làm RowVersionparent đổi cùng transaction. Slot version vẫn riêng; không tuyên bố parentversion tự theo dõi insertchild nếu thiếu Touch.

Lỗi UoW rollback/invalidate, không retry scope. Batch mộtSave/mộtCommit. Unit và EF tracker tests chứng minh điều phối/version original/modifiedflag, không chứng minh SQL rollback/unique/FK/concurrency thực tế.

Giai đoạn9 phải lấy cùng khóa và recheck availability khi insertAppointment. RowVersionslot không tự chặn insertbảngkhác. Không triển khai AppointmentService hoặc coi race liênmodule đã giải quyết hoàn toàn trước khi writer9 tồn tại.

## H. SOLID và pattern

SRP: generator chia giờ, mappings chuyển DTO, services chia theo Schedule/TimeSlot, repository chỉ persistence/query, controller bindHTTP. OCP: options điều chỉnh giới hạn hợp lệ, reuse quy tắc giờ/occupancy không viết lại toàn hệ thống. LSP: repository cũ giữ hợp đồng, bổ sung phương thức thực thi, không NotSupportedException. ISP: tách IScheduleService/ITimeSlotService/ITimeSlotGenerator/ISchedulePersistenceErrors. DIP: Application dùng interface repositories/UoW/current-user và TimeProvider, không DbContext.

Repository Pattern/UoW/DI/ServiceLayer/DTO được giữ. Options Pattern bind+startup validation tạiAPI, application nhận cấu hình đãvalidate. Không thêm CQRS/MediatR/calendarframework.

## I. Kiểm thử và sự cố đã xử lý

Kết quả cuối:
| Hạng mục | Kết quả |
|---|---|
| Restore | Thành công, không cài package mới |
| Backend Release build | Thành công,0warning/0error |
| Unit cases trong bộ an toàn |115passed,0failed; thêm69caseSchedule |
| Metadata/DI không kết nối SQL |20passed |
| Tổng bộ mặc định |135passed,0failed,0skipped |
| Frontend Vitest |66passed,0failed,10file; thêm17case |
| Frontend build/lint | Thành công, không warning |
| Pending model changes | Không có |
| Protected schema baseline18file |0thayđổi |
| Swagger |26Scheduleactions,22routepaths do một sốpath có nhiềuverbs |
| HTTP đọc an toàn | Health200, Doctor/Admin chưa đăngnhập401, Doctor không tồn tại404, dateinvalid400 |
| Browser preview/mockAPI390px | Formbatch/detail/Admin/Public hiển thị,0pageerror, detail không tràn ngang |

TRX: backend/TestResults/Phase8/phase8-safe.trx. Preview dùng browser đãcài và intercept mọi /api; **không phải fullstackghi dữliệu**. Bộ SQL integration/E2E cũ vẫn bị chặn/loại khỏi mặc định. Không báo các test đó Passed.

Đã phát hiện/sửa trong ràsoát: mount Availability nhầm nhánhloading làm thamchiếu profile chưasẵn; chuẩn hóa TimeOnlyseconds giữa HTMLinput và API; giữ modal không đóng khi đangghi. Một lượt build bị DLLlock vì API smoke đangchạy đã được xử lý bằng dừng đúng haihost tạm5001/5002 và build lại thànhcông. Lượt khởiđộngsandbox đầu tiên gặpDPAPI/Windowslogging/auth môi trường; host được duyệt chạy đúngWindowsidentity trên5002 đã kiểm traGET thànhcông. Không đổiAuth hoặc dataprotection settings để né lỗi môi trường.

Chưa chạy: tạo/ghi lịch thực, concurrentinsert, SQLunique/RowVersionconflict, transactionrollback/batchatomicity/crossmodulelockrace/FKdelete, đăng nhập role/ownership/fullstack với dữliệu thật và toànbộ regressionSQL. BookingCareDB hiện chưa có DoctorSchedule/TimeSlot, không tự seedDoctor/Patient/Appointment hoặc tạoAdmin để kiểm thử. Các luồng cần ghi chỉ chuẩn bị hướng dẫn cho người dùng.

## J. Database/dung lượng

Vẫn19bảng,8migration; không bảng/cột/index/constraint/migration mới. Metadata SQL chỉ đọc xác nhận rowversion timestamp8, unique indexes và FKNO_ACTION. DoctorSchedules/TimeSlots trước và sau đều0. Số database test cũ vẫn36, không thêm/xóa database. Không container/image/SQLite/backup phục vụtest, không reset/drop/truncate/cleanup dữliệu.

Không dependency mới. Output build/test thông thường bin/obj/dist/TRX có thể thay đổi; không có tải gói hoặc browser lớn. Bundle frontend cuối: JS372,31kB (gzip109,03kB), CSS11,55kB (gzip3,34kB). Không tự dọn cache hoặc MDF/LDF để lấy dung lượng.

## K. Hướng dẫn sử dụng và kiểm tra

Từ root:
```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
```
Terminal khác:
```powershell
cd frontend
npm.cmd run dev
```
Backend mặc định5000/Swagger; frontend5173. Giữ .env và connectionstring hiện có. Nếu backend cũ đangchạy, dừng đúng phiên và khởi độnglại để nạp mã mới; haihost smoke tạm đãdừng, không đổi cổng cấuhình. Không cần chạy migration.

Dùng tài khoản Doctor/Admin đãcó do người dùng quảnlý; không mật khẩu chung/tài khoảnseed mới. Doctor phảiactive, Useractive/roleDoctor và primarySpecialtyhợplệ. Authentication không yêu cầu emailverification.

Các luồng thủcông cần dữliệu được người dùng cho phép:
1.Doctor /doctor/schedules→Tạo mộtngày→chọn ngàyfuture/ca→preview→tạo→detail.
2.Tạo nhiều ngày→chọn thứ+from/to<=31ngày→previewdates/slots→gửi1request; thử ngàytrùng phải từchối cảbatch.
3.Detail→sửa note, thêmgiờ khôngtrùng; kiểmtra parentversionđổi.
4.Chọn slotfuturetrống→khóa+lýdo→xempublicẩngiờ; mởkhóa→giờtrởlạinếuvẫneligible.
5.Xóa slotchưa từngsửdụng; giữparent. Với slotcólịchsử sẵn có, phải409.
6.Admin /admin/schedules→lọcDoctor/chuyênkhoa/date/status→create/batch/detail dùngcùngluồng.
7.DoctorA gọi lịchDoctorB→404; thử rolekhác→403 với phiên được cấp.
8.Guest /doctors/:id→Lịchkhám→chọnngày/chuyểnkhoảng; khôngnútđặtlịch.
9.Haiclient cùngversion: Aghi, Bghi vớiversioncũ→409; tải lạithủcông.
10.Statusdeactivate khi Pending/Confirmedphải409, khônghủyAppointment; activate cầnslotfuture.

Không tự tạo Appointment để thửguard. Không xóa dữliệu sau thử.

Unit-only antoàn:
```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
```
Bộmặcđịnh: dotnet test backend/BookingCare.Tests --no-build -c Release. Frontend: npm.cmd test/build/lint theo [TestingGuide](TestingGuide.md).

## L. Quyết định kỹ thuật và việc giai đoạn9

- Dùng boolean admin nội bộ service để táisửdụng luồng; controller gán constant và service vẫn kiểm tra role/ownership, không nhận cờquyền từ client.
- DetailDTO lồng summary để chia sẻ listsummary; client/Swagger/docs dùng nhấtquán.
- Ghi chú lịch sử được sửa, giờ/ngày/Doctor bấtbiến; thuận tiện đínhchính, không mở chức năng đổi lịch.
- GlobalAdministrationlock ưu tiên tương thích modulecũ hơn throughput; giaiđoạn9 cần đo/tốiưu sau khi có bằng chứngSQL, không nới khóa tùytiện.
- Single/batchblock trạngtháitrùng trả409, không idempotent ghiđèlýdo.
- Listmanagement tốiđa366ngày để xem lịch sử; publicquery31ngày/lần trong90ngày tới; UIcatalog phântrang và Calendar tải đủpages.
- UIpreview theo defaultoptions, servervalidation quyếtđịnh khi configđổi; không thêm endpointconfigngoài26.
- Không thể kết luận SQL/fullstack productionready từ fake/tracker/metadata. Giữ giới hạn này khi triển khai9; không tạo DBtest hoặc khôi phục E2Eghi nếu chưa có chỉdẫn mới.
