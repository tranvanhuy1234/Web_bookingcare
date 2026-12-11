# Báo cáo giai đoạn 10 — Notification Management

Ngày bàn giao: 10/12/2026. Dừng ở giai đoạn10; chưa triển khai giai đoạn11.

## A. Tổng quan

Hoàn thành mã nguồn 32 chức năng NOT01–NOT32, 5 REST endpoint, Hub /hubs/notifications và hai background worker. Có in-app, event lịch hẹn, reminder, email tùy chọn/retry, frontend bell/dropdown/center/toast và cleanup phiên.

| Mức hoàn thành | Bằng chứng/giới hạn |
|---|---|
| Mã nguồn | Đã triển khai trong phạm vi |
| Unit/fake/metadata/DI | Backend317/317; frontend119/119 |
| SignalR thực tế authenticated | Chưa kiểm chứng; chỉ fake sender/client và smoke chưa JWT |
| SQL Server ghi/transaction/concurrency | Chưa kiểm chứng; chỉ metadata, query translation và SQL chỉ đọc |
| SMTP thật | Chưa gửi; email mặc định tắt |
| Fullstack với dữ liệu thật | Chưa chạy; preview trình duyệt mock toàn bộ API/Hub |

## B. Ma trận32 chức năng

Tất cả dòng là hoàn thành mã nguồn; bằng chứng fake/UI mock không thay kiểm chứng live.

| Mã | Chức năng | Nơi triển khai |
|---|---|---|
| NOT01 | Danh sách cá nhân | NotificationService/List, Repository Visible |
| NOT02 | Chi tiết | Detail và GET id |
| NOT03 | Số chưa đọc | CountUnreadAsync + context reload |
| NOT04 | Đánh dấu đọc | conditional MarkReadAsync |
| NOT05 | Đọc tất cả | conditional ExecuteUpdate |
| NOT06 | Lọc đã đọc | IsRead=true |
| NOT07 | Lọc chưa đọc | IsRead=false |
| NOT08 | Lọc loại | Type + NotificationFilters |
| NOT09 | Phân trang | PagedResult, page20/max100 |
| NOT10 | Realtime | Hub/Sender/useNotificationConnection |
| NOT11 | Toast | NotificationToast, fetch detail/dedup |
| NOT12 | Điều hướng | notificationRouteUtils |
| NOT13 | Đăng nhập lại | Provider reload persisted published rows |
| NOT14 | Nhiều tab | User connection registry + read/count invalidation |
| NOT15 | Patient đặt lịch | Created event/handler |
| NOT16 | Doctor lịch mới | Created recipient matrix |
| NOT17 | Xác nhận | Confirmed matrix |
| NOT18 | Từ chối | Rejected matrix |
| NOT19 | Hủy | Cancelled matrix |
| NOT20 | Đổi lịch | Rescheduled old:new key/new reference |
| NOT21 | Hoàn thành | Completed in-app |
| NOT22 | Không đến | System + AppointmentNoShow reference |
| NOT23 | Nhắc24h | ReminderScheduler |
| NOT24 | Nhắc2h | ReminderScheduler |
| NOT25 | Nội dung tự động | NotificationTemplateFactory |
| NOT26 | Email sự kiện | Policy + EmailNotificationProcessor |
| NOT27 | Email reminder | Same processor + eligibility |
| NOT28 | Theo dõi email | EmailStatus/EmailSentAt/RetryCount nội bộ |
| NOT29 | Retry | Initial0 + retry1..3 |
| NOT30 | Chống trùng | staged set + SQL lock + unique index |
| NOT31 | Công bố đến hạn | Dispatcher + DispatchWorker |
| NOT32 | Loại reminder vô hiệu | Eligible shared query/catch-up anti-join |

## C. Backend

Application bổ sung DTO/query/options/contracts và các service trong Services/Notifications. Infrastructure mở rộng NotificationRepository, IEmailSender/SmtpEmailSender và thêm NotificationWorkers/NotificationHostingExtensions. API thêm NotificationsController, NotificationHub, NotificationConnectionRegistry, NotificationUserIdProvider, SignalRNotificationSender, NotificationHubSecurityMiddleware. DI/lifetime theo Clean Architecture, Domain không phụ thuộc project khác. Hai workers đăng ký tại composition API, không làm thay đổi các repository DI tests.

## D. REST API

GET /api/notifications; GET /api/notifications/{id}; GET /api/notifications/unread-count; PATCH /api/notifications/{id}/read; PATCH /api/notifications/read-all. Đều Authorize, chỉ User hiện tại, Admin không đọc hộ. DTO Id string, không lộ email status/key/recipient. Chỉ visible published/due. ReadAt giữ lần đầu, mark-all conditional SQL, không cập nhật toàn bộ tracker. Xem NotificationManagementAPI.md.

## E. Sự kiện nghiệp vụ

AppointmentService gọi handler trước commit. Created cho Patient+Doctor; Confirm/Reject bởi Doctor chỉ Patient, bởi Admin cả hai; Cancel Patient/Admin cả hai, Doctor chỉ Patient; Reschedule cả hai, lịch mới; Complete/NoShow/reminder chỉ Patient. Dedup User kiêm hai vai trò. Không dùng role ưu tiên cao nhất để chọn route. NoShow không thêm enum, dùng System/reference riêng.

## F. Transaction và dedup

Save sớm lấy ID thật trong transaction lịch hẹn, tạo draft và reminder, save cuối rồi commit. Không SignalR/SMTP trước commit. NotificationCreator chỉ stage. Key thường id:event:user, reschedule old:event:new:user, reminder id:Reminder{hours}H:user. Scoped set/app lock/unique index bảo vệ từng lớp. Lỗi unique notification được ánh xạ409, không cố save lại context hỏng. Fake đã kiểm tra failure->rollback, save/commit ordering; SQL thực tế chưa kiểm chứng.

## G. Reminder

Mặc định24h/2h UTC từ timezone phòng khám. Chỉ Confirmed và mốc chưa qua; exact now được tạo. 5h chỉ2h, 1h không có. Cancel/Reschedule/Reject/Complete/NoShow/started loại khỏi dispatch/email. Không xóa lịch sử. Catch-up lấy due mới nhất mỗi appointment/user, tính cả sibling đã published để không phát lại mốc cũ vòng sau. Query translation có NOT EXISTS đã kiểm tra không mở SQL; dữ liệu cạnh tranh/downtime live chưa chạy.

## H. Hai worker

Dispatch mỗi10s, Email mỗi60s; batch50/max100, tuần tự, fresh scope từng item, graceful cancellation, lỗi item không phá batch, không log rỗng. **EnableHostedWorkers=false mặc định** để không tự publish/gửi trên DB chính. Email còn cần enable riêng. Một backend instance; chưa distributed locking/backplane. Dispatcher dùng Administration lock trước re-read rồi commit trước SignalR.

## I. Email

Email mặc định false, recipient allow-list bắt buộc khi bật. Không tự gửi đến mọi email DB chưa xác minh. Tái dùng SMTP hiện có, TLS ngoài loopback Development, secrets qua môi trường/user-secrets. Template generic tiếng Việt, HTML+plain và login URL tin cậy, không PHI/token. InitialRetry0; tối đa3 retry; Accepted->Sent/EmailSentAt, transient->Failed, permanent/unknown->NotRequired terminal, giữ retry count thực. Không có FailureReason/Sending column nên NotRequired bao gồm policy chặn retry. Không giữ SQL transaction khi gửi. SMTP accepted không chứng minh inbox; crash trước lưu có thể trùng. Không gửi thư thật trong phiên này.

## J. Frontend

NotificationContext dưới AuthProvider, key UserId+sid. Bell chung trong Header, link ở các portal, dropdown latest8, center /notifications phân trang20 và filter/read/type/date, list nhóm hôm nay/hôm qua/trước đó chỉ trên trang. Icon/type/read label, text React an toàn. Toast5s/max3, dedup5000ID, không tự read, không phát lịch sử login/reconnect. Count lấy REST, không +1 hoặc ép0. Reconnect bounded/401403 stop; token factory lấy JWT mới nhất và refresh cơ chế cũ. Logout/off/abort/clear; chặn response chậm của A ghi B. Header không mở connection riêng.

Đã bổ sung authReturnUrl chỉ cho /notifications và các booking path đã được phép để guest quay lại trung tâm sau login. Browser mock390/1440 không overflow/runtime error, read-all và dropdown Escape đạt; không phải fullstack thật.

## K. SOLID và pattern

SRP: creator/template/recipient handler/reminder/dispatcher/email/service tách trách nhiệm. DIP: repository/UoW/email/realtime interfaces ở Application. OCP qua loại event/template; không dựng Strategy hierarchy khi một factory thuần đủ dùng. Repository encapsulate SQL và conditional updates; Unit of Work giữ transaction lịch hẹn. DI scoped processor/repository, singleton pure template/options/time/registry, hosted workers chỉ ScopeFactory. Options validate startup; riêng ReminderHours postconfigure thay giá trị array bound để không append mảng mặc định thành [24,2,24,2].

## L. Kiểm thử thực hiện

| Kiểm tra | Kết quả |
|---|---|
| dotnet restore | Up-to-date, thành công |
| Backend Release build | Thành công, 0 warning/0 error |
| Backend unit-only |297 passed,0failed,0skipped |
| Backend default safe |317 passed,0failed,0skipped;297unit+20metadata/DI |
| Unit mới Phase10 |78 case so baseline239 |
| Frontend |119 passed/15files,0failed;32case mới so baseline87 |
| Frontend build/lint | Thành công, lint không cảnh báo |
| EF pending-model-changes | No changes |
| Protected migration/SQL files |18 kiểm tra hash,0thay đổi |
| API startup/Swagger | Khởi động5002 với worker/emailOFF;5 action hiện đủ |
| REST chưa đăng nhập |5/5 trả401, gồm PATCH bị chặn trước service |
| Query token REST |401 |
| Hub negotiate chưaJWT |401 |
| Hub origin sai |403 |
| Browser UI mock | center/badge/dropdown/readAll/390+1440/0runtime error |
| SignalR live JWT/SMTP/fullstack thật | Không chạy |
| SQL write/integration/concurrency | Không chạy, guard giữ nguyên |

TRX ở backend/TestResults/Phase10/phase10-default.trx và phase10-unit.trx. File phase10-notifications.trx là lượt69case trước bổ sung8realtime tests và1case lỗi adapter email không rõ kết quả; final default bao đủ78. Bộ safe có0skipped do filter không chọn SQL tests; **không có nghĩa SQL integration passed**. Các test source SQL vẫn Skip/config E2E bị chặn. Đã sửa lỗi binding reminder phát hiện lúc startup và lỗi mock ISingleClientProxy trước lượt final pass.

## M. Database và dung lượng

SQL chỉ đọc xác nhận19 bảng nghiệp vụ,8migration, Notifications=0, Appointments=0, AppointmentStatusHistories=0. SQL Server có thêm __EFMigrationsHistory và bảng công cụ sysdiagrams đã tồn tại, không tính vào19 bảng nghiệp vụ. Không thêm cột/index/migration; Notification enum/model/config giữ nguyên; EF pending check và18hash protected không đổi.

Không tạo testDB/container/SQLite/backup/fake rows.36 DB test cũ tổng2019.25MB giữ nguyên, không xóa. Không cài browser/NuGet mới. Chỉ thêm @microsoft/signalr10.0.11 cần cho realtime (+16 package khi npm install, gồm dependency trực tiếp và transitives); không nâng framework khác. Frontend JS467.31kB/gzip133.35kB, CSS14.08kB/gzip3.99kB theo final build. Chi tiết đo dung lượng bổ sung tại Phase10Verification.txt; không tự dọn dependency/artifact/database.

## N. Cách chạy và kiểm tra sau bàn giao

```powershell
dotnet run --project backend/BookingCare.API --launch-profile http
cd frontend
npm.cmd run dev
```

Cổng giữ5000/5173, .env và connection string giữ nguyên. Trước bật worker, dừng backend instance cũ và chỉ chạy một instance. Mặc định worker/email tắt: các draft mới vẫn được lưu cùng lịch hẹn nhưng chưa hiện REST cho đến khi bật worker được phép.

Với dữ liệu/tài khoản được cho phép: bật Notification:EnableHostedWorkers, giữ Email false; Patient đặt lịch -> Doctor/Patient thấy event sau commit/publish; Doctor confirm -> Patient nhận notice và reminder hợp lệ; mở2tab, đọc tạiA -> B reload count. Kiểm tra Received chỉ ID, không token/content log. Thử cancel/reschedule trước giờ reminder, downtime/catchup và verify chỉ latestdue. Không thao tác với lịch/tài khoản thật khi chưa được phép.

Mở bell để xem recent8, Xem tất cả để lọc/phân trang, click từng item đánh dấu đọc và điều hướng theo reference, ReadAll reload count. Login lại/reconnect tải lịch sử nhưng không toast hàng loạt.

ReminderHours mặc định[24,2], không sửa thành mốc ngắn trên dữ liệu thật để thử. Email bật riêng cần allow-list recipient được phép, SMTP TLS và secret ngoài repo; xem EmailNotificationDesign.md. Không có credential mẫu thật. SMTP test thủ công chỉ khi có xác nhận địa chỉ/lịch/dữ liệu.

```powershell
dotnet test backend/BookingCare.Tests --no-build -c Release
dotnet test backend/BookingCare.Tests --no-build -c Release --filter "FullyQualifiedName~BookingCare.Tests.UnitTests"
cd frontend
npm.cmd test
npm.cmd run build
npm.cmd run lint
```

Không cần DB test. Có thể dùng Preview-NotificationUI.mjs chỉ mock toàn bộ API/Hub khi Vite chạy.

## O. Module trước đã chỉnh

| File/nhóm | Lý do/phạm vi |
|---|---|
| AppointmentService.cs | Gắn event trong transaction, thêm save lấy ID; không đổi state machine/giá/ownership |
| AppointmentPersistenceErrors.cs | Map đúng unique index notification409 |
| Application.DependencyInjection.cs | Đăng ký notification services |
| INotificationRepository/NotificationRepository | Query cá nhân/eligibility/conditionalread/dedup, giữ contract cũ |
| IEmailSender/SmtpEmailSender | Kết quả typed và multipart, giữ bool API recovery |
| API Program/AuthenticationExtensions/appsettings | DI/options/hub JWT query scope/workers, giữ validation/session auth |
| Frontend main/Header/routes/layouts/vite | Provider/bell/route/proxy Hub |
| useProfileQueries.js | reload callback ổn định cho subscription, không đổi query nghiệp vụ |
| Login/Register/PublicRoute + authReturnUrl | Cho phép quay lại /notifications chính xác |
| AppointmentHarness | Fake handler, giữ hồi quy giai đoạn9 |

Không đổi Schedule service/entity/config/migrations. Backend317 và frontend119 bao gồm baseline239/87 trước đó. Authentication không bắt xác minh email trở lại.

## P. Quyết định và giới hạn

Workers mặc định tắt để bảo vệ DB chính; cần opt-in khi vận hành. Email đòi allow-list cả Production vì không có bằng chứng email đã xác minh/đồng ý; thuận tiện audit nhưng phải quản lý danh sách. Một generic email template tránh rò PHI; người nhận login để xem nội dung. Terminal permanent/unknown dùng NotRequired vì không được thêm schema; đổi lại không biết lý do terminal qua API.

Chỉ một instance, không exactly-once email/realtime/toast liên thiết bị. Revoked idle connection đóng ở expiry/lần gửi tiếp, không ngay lập tức; session validation và send vẫn có race nhỏ, payload không PHI và REST authorize lại. Mất event vẫn bù REST. Bounded reconnect có thể cần mở dropdown/reload sau outage kéo dài. Không phủ nhận race reminder/SMTP sau re-read, không giữ lock mạng.

Chưa kiểm chứng SQL rollback/locks/unique/concurrency, live authenticated SignalR/multi-tab/expiry, SMTP acceptance/inbox, TLS thực tế và fullstack business writes. Muốn kiểm chứng cần tài khoản, lịch và recipient được phép cùng cấu hình SMTP; không tự tạo dữ liệu hoặc DB riêng. Chưa thực hiện giai đoạn11.
