# Frontend Schedule Management

React JavaScript, Fetch/apiClient, auth Context và RoleRoute hiện có; không package/calendar framework mới. Routes Doctor /doctor/schedules và /doctor/schedules/:id; Admin /admin/schedules và /admin/schedules/:id. DoctorLayout/AdminLayout có liên kết Lịch làm việc; không mở lịch hẹn.

## Trang và component

DoctorSchedulesPage/ManageSchedulesPage dùng DoctorScheduleList/AdminScheduleList trong SchedulePages. DoctorScheduleDetailPage/AdminScheduleDetailPage dùng ScheduleDetail chung với cờ admin, không copy nghiệp vụ.

ScheduleCalendar có monthgrid, dayview và weekview7ngày Monday–Sunday cuộn ngang khi nhỏ; điều hướng trước/sau/hôm nay/date input. Month bấmngày chuyển day, hiển thị active/inactive và sốslot. Day/Week tải detail cácngày cólịch để hiển thị TimeSlotGrid; đây là requestfrontendtheongày, không ORMqueryN+1slot. useSchedules tải hết các page list, không mặc định chỉ10ngày. Khi đổi khoảng, abort request cũ, không hiển thị dữ liệu khoảng cũ.

ScheduleForm dùng mode mộtngày/batch/add để chia sẻ TimeRangeInput và TimeSlotPreview; batch chọnthứ+datepreview/ngày/slot/tổnggiờ, chỉ gửi1batchrequest. Admin chọn Doctor qua API phântrang/tìmkiếm, không loadtoànbộcatalog. CatalogSelect dùng cho Doctor/Specialty filter; requestdebounce400ms và abortcleanup. API/backend là nơi xác nhận eligibility và giờ cuối cùng; previewfrontend theo defaults06–22/90/31, nếu configserverđổi hẹp hơn thì lỗi server được hiển thị. Không thêm endpointconfig ngoài26đãduyệt.

TimeSlotGrid dùng nhãn+ màu, không lộPatient. Slotbooked/expired không được chọn sửa; activeguard cho block/unblock. Delete cóconfirm, serverquyếtđịnhlịchsử nên có thể từchối slotnhìntrống nhưng từngđượcsửdụng. BlockTimeSlotModal cólýdo,busy,error. Batch chỉ chọn trạngtháithíchhợp, không âm thầm bỏ slotlỗi.

ScheduleDetail cho note/add/status/single/batchblock/delete. Giữ phiên bản ở snapshot hiện tại, gửi RowVersion; add gửi ScheduleRowVersion, delete URLencodequery. Sau success tải lại và xóaselection;409 giữ nội dung đangsửa/thôngbáo/nút tải lại, không tựretry hoặc giảđịnhthànhcông. Modal khóa nútclose/submit khi đangghi.

## API và hooks

scheduleService có doctor/admin adapters cùng12methods,2publicmethods. Reuse apiClient auth, refresh/single-flight/cancellation hiện có. Chuyển HTMLtime HH:mm thành HH:mm:ss trước request, không biến WorkDate thành instant. Không đổi cơ chếJWT/cookie hoặc tạo storagetoken.

useCalendar quản lý date/view/range/move/today; useSchedules load allpages; useAdminSchedules reuse useProfileList, filterresetpage1/keyworddebounce; useScheduleDetail reuse detailhook. useAvailableSlots tách loading/error cho dates vàslots, abort stale requests, chọnngàyhợplệ hoặc resetempty khi reload khôngcònngày.

dateUtils dùng Intl zoneAsia/Ho_Chi_Minh cho clinic today; phép toáncalendar UTCcomponents chỉ để cộng ngày/weekday, không đổi giờkhám theo trìnhduyệt. timeUtils preview chuẩn00/30, không là nguồn dữliệuchínhthức.

## Public DoctorAvailability

DoctorDetailPage chỉ mount availability sau khi profile đãload. Default7ngày, chuyểnkhoảng vàchọnngày, tốiđa90ngày tới. Public chỉtime/date/availablecount, không chọnslotđểđặtlịch, khôngnútbooking. Empty: “Hiện tại bác sĩ chưa có khung giờ khám còn trống.” Có snapshotdisclaimer, loading/error/reload vàngàyvừahếtgiờtrống.

## Kiểm thử

17case mới RTL/service, tổng66case/10file; kiểm tra generatorpreview, calendarboundaries/views/paging, formvalidation/singlebatchrequest/conflictgiữform, selection,availabilityempty/error/data/cancellation,publicdetailintegration, TimeOnlyformat vàdeleteversionencoding. BộtestkhôngSQL, khôngE2Eghi.

scripts/Preview-ScheduleUI.mjs dùng browser đãcài, intercept tất cả /api bằng dữliệugiả kể cảauth; kiểmtragiao diệnDoctor/Admin/Public390px, khôngSQL/seed/browserinstall. Đây là UI môphỏng, không là fullstacktest. BộPlaywrightE2Eghi cũ vẫn bịchặn theoTestingGuide.
