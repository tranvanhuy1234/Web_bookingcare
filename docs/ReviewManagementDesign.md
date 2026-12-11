# Review & Rating — thiết kế giai đoạn11

Ngày cập nhật:10/12/2026. Phạm vi50 chức năng REV01–REV50,20REST endpoint. Không tạo bảng, cột, index, enum value, rowversion hoặc migration. Không triển khai Chat/Audit/Statistics toàn hệ thống.

## Thành phần

Application: IReviewService/ReviewService (Patient CRUD/restore/eligibility và đọc), IReviewModerationService/ReviewModerationService, IReviewReplyService/ReviewReplyService, IRatingService/RatingService, ReviewAccess, ReviewModerationPolicy, ReviewVersion, ReviewValidation, ReviewMappings và ReviewNotificationHandler. Request/response/read model tập trung tại DTOs/Reviews/ReviewDtos.cs; service interfaces ở Interfaces/Services/IReviewService.cs. Không mediator/event bus hoặc service locator.

Infrastructure: mở rộng ReviewRepository; DoctorRepository projection/sort; ReviewPersistenceErrors; interceptor timestamp có nhánh riêng cho Review. Controller chỉ bind/authorize/gọi service và trả typed ActionResult. Domain/EF configuration/snapshot giữ nguyên.

## Điều kiện và quyền

Patient phải có User/session/role hợp lệ và profile hoạt động khi ghi. Appointment đúng Patient và Completed. Không áp lại điều kiện tạo lịch mới: Doctor ngừng nhận khám hoặc không còn public không tự làm mất quyền đánh giá lịch sử; không ép đủ DOB/avatar/address, không email verification và không giới hạn tuổi lịch.

GET eligibility kiểm tra ownership trước khi trả ExistingReviewId, hỗ trợ review đã xóa; không ghi. Backend recheck khi ghi. Patient đọc mọi trạng thái đánh giá của mình, kể cả detail đã xóa để hỗ trợ restore. Danh sách thông thường chỉ chưa xóa. Profile ngừng hoạt động được đọc lịch sử đúng role nhưng không ghi; CanAction phản ánh điều kiện profile.

Doctor chỉ đọc Published/chưa xóa/AppointmentCompleted thuộc hồ sơ của mình; không dùng query moderationStatus để mở quyền. Doctor DTO ẩn danh reviewer, không PatientId/AppointmentId/Email/Phone/DOB/Reason. Doctor inactive/deleted không được phản hồi. Admin xem cả deleted khi chọn IsDeleted, không sửa rating/comment, không xóa Review, không giả danh reply. Cả PatientUserId và DoctorUserId của Review đều không được tự kiểm duyệt dù có roleAdmin.

Public phải qua điều kiện Doctor.PublicEligible cũ; Review Published, chưa xóa và lịch Completed. PublicReviewDto riêng chỉ id/rating/comment/anonymous name/reply/times/verified completed. Không gửi danh tính để CSS che.

## Tạo, chỉnh sửa, xóa và khôi phục

Một Appointment có tối đa một bản ghi Review, kể cả đã xóa (unique AppointmentId không filtered). Create mới Pending, không reply/decision. POST gặp review chưa xóa trả409. POST gặp đã xóa khôi phục cùng ID/AppointmentId/CreatedAt, cập nhật rating/comment, clear DeletedAt/reply, không INSERT mới.

Restore Pending/Published/Rejected trở về Pending và xóa quyết định cũ. Restore Review từng Hidden giữ Hidden, ModeratedBy/At/Reason; chỉ Admin Publish lại sau khi xem nội dung hiện tại. Không có lịch sử nội dung/kiểm duyệt đầy đủ.

Patient sửa Pending/Published/Rejected; Hidden bị chặn. Chỉ khi rating/comment chuẩn hóa thật sự đổi mới ResetPending, clear decision/reply, touch timestamp. No-op không save, không clear reply, không notification và không đổi version. Rejected resubmit dùng PUT hiện có, nội dung không đổi không tạo vòng kiểm duyệt mới.

DELETE chỉ soft delete, giữ Review/Appointment/Notification. ExpectedVersion qua X-Expected-Version. Không physical delete API.

## State machine

| Từ | Thao tác | Đến |
|---|---|---|
| Pending | Admin approve | Published |
| Pending | Admin reject, reason | Rejected |
| Published | Admin hide, reason | Hidden |
| Hidden | Admin publish | Published |
| Pending/Published/Rejected | Patient đổi nội dung | Pending |

Không Rejected->Published, Published->Rejected, Hidden->Pending edit hoặc kiểm duyệt deleted. IsDeleted độc lập status. Không tự kiểm duyệt theo số sao. UI nhắc Admin không từ chối chỉ vì điểm thấp; hệ thống không tự phát hiện động cơ thiên vị/PHI hoặc thay thế người kiểm duyệt.

Một DoctorReply trên Review Published. POST không ghi đè reply; PUT/DELETE đòi reply tồn tại và current version. PUT no-op không touch/notify. Create reply thông báo Patient; edit/delete reply không notify. Không reply moderation riêng; Admin hide toàn Review nếu vi phạm.

## Đồng bộ và phiên bản

ReviewAccess: Begin -> Administration app lock -> Appointment app lock theo ID -> user locks tăng dần -> revalidate actor/profile/ownership -> read tracked Review kể cả deleted -> ExpectedVersion -> rules -> mutate -> Save -> optional notification -> Save -> Commit. Cùng khóa Appointment hiện có; không khóa in-memory thay SQL. Global Administration lock ưu tiên an toàn nhưng serialize cả các Review khác Appointment, có thể hạn chế throughput.

ReviewVersion là SHA256 hex64, binary length-prefixed/null-aware của toàn bộ nội dung/quyết định/reply/deleted/timestamps/IDs. DateTime dùng Ticks không phụ thuộc Kind khi round-trip SQL. Token không phải auth; thiếu/sai định dạng400, stale409 CONCURRENCY_CONFLICT trong cùng khóa với cập nhật.

Touch Review chọn max(now,previous+1tick). Interceptor chỉ riêng Review giữ timestamp đó và bảo đảm tăng so OriginalUpdatedAt khi đồng hồ bằng/lùi; các entity khác giữ chính sách cũ. Sau save đầu mới tính event version, nên key dựa timestamp cuối thực sự chuẩn bị lưu. Unit frozen-clock và interceptor metadata bảo vệ tránh gộp hai lần kiểm duyệt hợp lệ. Không tương đương SQL rowversion: writer ngoài protocol/sửa timestamp hoặc toàn trạng thái quay lại giống trước vẫn có thể gây ABA; chưa chứng minh concurrency SQL thực tế.

Unique index là lớp cuối cho create/restore. ReviewPersistenceErrors chỉ map unique đúng IX_Reviews_AppointmentId, notification dedup, DbUpdateConcurrency và lock timeout/deadlock; không biến mọi DbUpdateException thành duplicate. Rollback giữ lỗi gốc, UoW clear tracker/invalidate như trước; không retry cùng scope.

## Notification

Approval: Patient System + Doctor NewReview lần đầu; reject/hide/publish/reply-create: Patient System. Không báo toànAdmin, không NewReview khi ReviewPending, không email. Same-user hai vai trò chỉ một notification Patient.

Key Patient Review:{id}:{kind}:{post-save-version}:{user}; Doctor Review:{id}:FirstPublished:{doctorUser}. Key <200, không chứa comment/reason. Marker Doctor kiểm tra bằng cơ chế creator/dedup/index cũ; ngăn stage NewReview lại khi Patient sửa rồi được phê duyệt lại. Marker không chứng minh recipient đã nhận.

Review + notification draft trong cùng transaction; notification lỗi rollback. Không SMTP/SignalR trong transaction. Worker cũ publish/gửi invalidation sau commit, không hub/worker mới. ReferenceType Review.Patient/Doctor, ReferenceId reviewId string; EmailStatus NotRequired. Event history có thể còn trỏ tài nguyên đã ẩn/xóa; REST kiểm tra lại và trả404 nếu mất quyền, không xóa lịch sử để che sự kiện.

Workers/email mặc địnhOFF giữ nguyên. Không chạy worker hay gửi thật để kiểm chứng. SQL atomicity/locks/constraint/aggregate/concurrency và fullstack thật còn Not Verified; xem Phase11Report.md.
## Hướng dẫn15luồng kiểm chứng thủ công (chưa chạy trên DB thật)

Chỉ dùng tài khoản/lịch Completed/dữ liệu được người dùng cho phép. Không tạoDBtest, sửaSQL để épstatus, đổiclock hoặc gửi mail.
1. Patient Completed -> chọn sao/comment -> POST201, Pending; public/Doctor không thấy.
2. Admin khác tác giả/Doctor -> approve đúng version -> Published; không sửa rating/comment.
3. Với worker được phép, approval draft -> PatientSystem/DoctorNewReview; event chỉID, REST mới có nội dung.
4. Guest DoctorDetail -> publishedanonymous và summary/distribution khớp toàn tập.
5. Doctorowner -> replycreate -> PatientSystem; doctor khác không truy cập.
6. Patient edit Published -> Pending, decision/replyreset, ratingkhôngtính; noop giữversion/reply.
7. Admin rejectreason -> Patient xemreason -> thayđổinộidung/gửilạiPending.
8. Patient softdelete -> public/Doctor/summaryloạiReview, row/Appointment/historykhôngmất.
9. Patient POST đánhgiálại -> cùngReviewId/CreatedAt, khôi phụcPending phù hợp.
10. Admin hideReason -> khôngpublic/summary, Patient không editthường.
11. Hidden deleted rồi restore giữHidden; Admin xemcurrentversion và Publish lại mớipublic.
12. Patient/Doctor foreignresource404; Adminownauthored/Doctorreceived403; Guest không private.
13. Hai create hoặc restore đồng thời -> chỉ một thànhcông, requestcòn lại409, uniqueAppointmentId giữđúng.
14. AdminđangxemA, Patientedit/DoctorreplytạoB -> stale409; UIreload không tựapprove; notificationfailure rollbackReview nguyên tử.
15. Tập Doctor có nhiều mứcReview/khôngReview -> ratingASC/DESC đặtunratedcuối, count/idtie-break, sorttrướcpage vàfilterfee/specialty vẫnđúng.

Đây là kịch bản chờ kiểm chứng, không đánh dấuSQL/concurrent/fullstack Passed từ unit/preview.
