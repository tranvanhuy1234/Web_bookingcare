# Thiết kế Schedule Management — giai đoạn 8

## Audit

Giữ .NET10/EF10.0.15, SQL Server và React JavaScript/Vite/Fetch. Không Git repository trong workspace nên không có diff/commit; không init/reset. Build nền thành công. Repository/UoW, Auth/Policy/current-user và cơ chế khóa từ các giai đoạn trước được giữ.

Source và truy vấn metadata chỉ đọc BookingCareDB xác nhận DoctorSchedules có WorkDate date, Note nvarchar(500), RowVersion timestamp8, unique DoctorId+WorkDate. TimeSlots có time(0), BlockReason nvarchar(255), RowVersion timestamp8, unique schedule+StartTime, check End>Start, duration1800giây và phút00/30. time(0) không lưu phần giây; input backend vẫn từ chối phần giây trước khi ghi. FK NoAction. Không thiếu thành phần bắt buộc; không cần thêm bảng/cột/index/constraint/migration.

## 40 chức năng trong mã nguồn

| Mã | Triển khai |
|---|---|
| SCH01–02 | Doctor list/detail, ownership UserId→DoctorId |
| SCH03–06 | Create một ngày/batch, nhiều ca, generator30phút |
| SCH07–08 | Note-only và thêm giờ nguyên tử |
| SCH09 | Xóa vật lý slot tương lai chưa từng có Appointment |
| SCH10–14 | Block/unblock/lý do và batch all-or-nothing |
| SCH15–16 | Status deactivate/activate có guard lịch hẹn/future |
| SCH17–20 | Calendar ngày/tuần/tháng, derived slot status |
| SCH21–24 | Admin list/detail/create/batch |
| SCH25–31 | Admin note/add/delete/block/batch/status dùng cùng services |
| SCH32–36 | Tên Doctor, DoctorId, SpecialtyId, date/status, sort/page SQL |
| SCH37–40 | Public dates/slots, DoctorDetail availability/chọn ngày |

Đây là phạm vi mã nguồn, không đồng nghĩa40 luồng đã được ghi thử trên SQL Server; xem Phase8Report.

## Các thành phần

ScheduleOptions có EarliestWorkingTime06:00, LatestWorkingTime22:00, MaxScheduleDaysAhead90, MaxBatchDays31, ClinicTimeZone Asia/Ho_Chi_Minh. API bind Options, ValidateOnStart, cấp snapshot singleton cho Application; generator singleton chỉ dùng options. TimeProvider.System singleton hiện có được dùng lại, ScheduleClock scoped đổi UTC sang clinic zone, không DateTime.Now. Không cấu hình duration khác30phút.

TimeSlotGenerator thuần túy kiểm tra1..32ranges, mốc00/30, không giây/phần giây, trong giờ cấu hình, không qua đêm; sắp xếp và chia30phút; overlap A.start<B.end && B.start<A.end. Hai ca liền nhau hợp lệ. Không tự làm tròn hoặc sinh slot nghỉ.

ScheduleService điều phối ngày, ownership, create/batch/note/status/query availability. TimeSlotService điều phối add/delete/block/unblock/batch. ScheduleAccess chia sẻ quyền/khóa/transaction; ScheduleMappings là mapping thuần túy. ScheduleRules chứa input validation/version/reason/status/occupancy; không thêm validator framework. Controller chỉ bind HTTP/gọi service.

Mở rộng DoctorScheduleRepository và TimeSlotRepository cũ; thêm purpose-specific DeleteUnused, không mở generic xóa entity root. ExpectVersion gán EF OriginalValue từ client. ISchedulePersistenceErrors tách nhận diện EF/SqlException ở Infrastructure; Application không reference EF hoặc SQL. Repository không SaveChanges/IQueryable contract, không service locator.

## Ngày, trạng thái và lịch sử

Ngày làm việc từ clinic today đến today+90, bắt đầu đúng now đã expired. Batch tối đa31ngày inclusive, DaysOfWeek không trùng/phải có ngày, recheck thời gian sau chờ khóa. Một ngày trùng hoặc slot không tương lai từ chối toàn request; không bỏ qua.

Một schedule mỗi Doctor/ngày, inactive không cho tạo đè. DoctorId/WorkDate bất biến. Note tối đa500, có thể chỉnh ghi chú lịch sử để sửa thông tin; không sửa giờ cũ. Add chỉ scheduleactive/Doctoreligible/future/ngày hợp lệ, kiểm tra overlap với mọi slot cũ kể cảblocked.

Delete chỉ future+không bất kỳ Appointment nào+version; không xóa parent khi slotcuối bị xóa. BlockReason bắt buộc<=255, trim; block/unblock cần active/future/notoccupied/đúngschedule/version. Đã đúng trạng thái trả409; batch tối đa32IDkhácnhau, validate toàn bộ trước thay đổi.

Pending/Confirmed/Completed/NoShow chiếm chỗ. Cancelled/Rejected/Rescheduled không chiếm chỗ nhưng vẫn giữ lịch sử chặn delete. ScheduleRules.Occupying dùng chung với AppointmentStates ở Infrastructure. Deactivate chặn Pending/Confirmed, không hủy lịch, không đổi cờslot. Activate cầneligible/datehợplệ/ít nhất1slotfuture, không tự mởblock.

Status ưu tiên Booked→Expired→Blocked→Unavailable→Available. Boolean và số đếm giữ độc lập, có thể chồng lấn. Derived fields không lưu cột.

## Availability

Dùng cùng DoctorRepository.PublicEligible từ giai đoạn7: Useractive!deleted+roleDoctor, Doctoractive!deleted+primarylinkactive+Specialtyactive!deleted. Không emailverified/lockout gate mới. Scheduleactive, slotfuture, khôngblocked, khôngoccupied. Public eligibility lặp trong query SQL để tránh chỉ kiểm tra preflight rồi quên điều kiện lúc lấy data.

SQL lọc/đếm dates/slots trước materialize; list summaries projection/count và paging ở server, detail chỉ1aggregate+1occupiedIDquery+eligiblequery, không tải Appointment Entity hoặc N+1 trên slot. Public DTO không note/reason/version/Patient. Availability không giữ chỗ.

## Transaction, RowVersion và đồng bộ

Mọi mutation dùng transaction UoW hiện có. Thứ tự: Administration→Doctor→primarySpecialtyIDs tăng dần→Schedule (nếu đã tồn tại)→UserIDs actor/target tăng dần; re-read state sau khóa, check actor/eligibility. Khóa app transaction-scoped, release khi commit/rollback; schedule lock bảo vệ toàn bộ collection slot, không cần lấy từng slotlock.

Administration là khóa coarse có sẵn, đánh đổi throughput để đồng bộ với User/Doctor/Patient writes. Specialty writes dùng specialtylock, được phối hợp bằng cùng resource; writer chỉ lấy subset không được đảo thứ tự. New schedule chưa có ID thì Administration+Doctor bảo vệ duplicate ngày, SQL unique là hàng rào cuối.

Schedule/TimeSlot client version phải Base64 đúng8byte. So sánh với bản vừađọc rồi đặt EF OriginalValue, không chỉ thay bằng currentversion. Touch parent force modified UpdatedAt cho note/status/add/delete/block/batch: thay collection sẽ update parent RowVersion trong cùng transaction. Slot version vẫn bảo vệ từngslot; parenttouch không làm slotversion tự đổi. No-op note/status cũng touchparent; block/unblock trùng trạng thái trả409.

Save một lần và Commit một lần cho mỗi mutation, batch không commit từng phần. UoW lỗi rollback/invalidate scope, không retry trong scope cũ. EF concurrency/SQLunique/FK được map409, không lộ thông tin SQL. Các kiểm tra này đã kiểm thử logic/tracker bằng unit, chưa kiểm chứng concurrentrequests hoặc rollback SQL thực tế.

Giai đoạn9 khi tạo/sửa Appointment phải tuân thủ cùng Administration→Doctor→Specialty→Schedule→User, kiểm tra trạng thái sau khóa, bảo vệ slot/capacity với filteredunique hiện có và phối hợp RowVersion/parenttouch. RowVersion ở bảngslot không tự chặn INSERTAppointment vào bảngkhác. Writer SQL ngoài quy ước hoặc module9 chưa có không được coi là đã giải quyết hoàn toàn race.
