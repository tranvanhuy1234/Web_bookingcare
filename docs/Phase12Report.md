# Giai đoạn 12 — Chat Management

Ngày10/12/2026 (GMT+7), workspace D:\datlichkhambenh. Đã hoàn thành mã nguồn trong phạm vi50chức năng/18REST/ChatHub, với giới hạn định dạng file ghi rõ bên dưới. Không triển khai giai đoạn13 Audit Log.

## A. Tổng quan

Appointment Chat giữa Patient và Doctor thực sự của lịch hẹn. Có conversation list/search/filter/paging/archive/mute, text/ảnh/tài liệu riêng tư, reply/edit/tombstone, optimistic retry, read receipt/unread, realtime/presence/typing/reconnect, tích hợp notice/header/Appointment. Không Admin đọc Chat, Direct/Group, file public hoặc schema mới.

Mức hoàn thành phải phân biệt:
1. Mã nguồn: đã triển khai.
2. Unit/fake/metadata/DI và frontend mock: đã chạy, đạt.
3. SQL Server writes/unique race/applock/rollback thực: chưa kiểm chứng.
4. SignalR có đăng nhập, WebSocket và revoke nhiều phiên thật: chưa kiểm chứng.
5. Private upload/download/reparse/malware security thật: chưa kiểm chứng toàn diện; validator tests chỉ memory/path/fake.
6. Fullstack với dữ liệu thật: chưa chạy, không được suy ra từ preview.

## B. Cấu trúc mã nguồn

Application: DTOs/Chat, Interfaces/Chat, Options/ChatOptions, Services/Chat (authorization, conversation, message, write coordinator, rules, notice handler).
Infrastructure: repositories mở rộng có scope/projection, Storage/ChatAttachmentValidator và LocalChatFileStorageService, Realtime/InMemoryChatPresenceService, Persistence/ChatPersistenceErrors, ChatInfrastructureExtensions.
API: Controllers/ConversationsController và MessagesController, Hubs/ChatHub, Realtime/SignalRChatSender, Models/ChatQueries, DI/config/rate/securitymiddleware.
Frontend: services conversation/message/chatSignalR, ChatContext/ChatBoundary, hooks, utils/messageUtils, pages/chat và components/chat, src/chat.css.
Tests: UnitTests/Chat bảy file (một harness, sáu suite), frontend ChatApi/ChatMerge/ChatComponents/ChatSession/ChatBlob, scripts/Preview-ChatUI.mjs.

## C. Conversation Management

Đúng hai UserId khác nhau, thuộc Appointment, role/profile/owner/member xác minh hiện hành. GET eligibility không ghi. CreateOrGet transaction+unique,201/200. Pending/Confirmed/Completed cho ghi nếu đủ điều kiện; bốn status đóng và inactive conversation chỉ history/read/prefs. Profile inactive vẫn có thể đọc lịch sử với account/role hợp lệ; không gửi/realtime.

List query không N+1, keyword tên peer/mã lịch, archivefalse mặc định, unreadfilter, sort LastAt??Created DESC/IdDESC, preview tombstone, count server. Archive/mute ownmember idempotent; receive unarchive recipient; mute giữ liveChat/unread, không tạo notice/backfill.

## D. Message Management

Sender server-derived, GUID khác rỗng, text thuần<=4000, replysameconvo/live. Edit owntext<=15phút+hash, deleteowntype<=15phút tạo tombstone. Database giữ content cũ do constraint; response/quote/file bị redacted. Idempotency khóa theo unique sender+GUID; retry không tăng side effect, không resurrect. Original payload sau sửa/xóa không được lưu riêng nên chỉ trả currentstate hoặc conflict theo field còn biết.

## E. SignalR

/hubs/chat,4methods/10events, payloadIDtối thiểu. Thực hiện join/leave canonical conversation:{id}; sender check membership hiện tại, eligibleprofile và sid/expiry từng connection trước delivery, không broadcast group bằng niềm tin. Message/read/typing/presence tới tabđãjoin; list/count tới tất cả tabmember hợp lệ. QueryJWT chỉ exactHubroutes, Originallowlist, redaction. NotificationHub behavior giữ nguyên qua shared factory/securityhelper.

## F. Private File Storage

storage/private/chat dưới contentroot, không static/public/avatar/specialty overlap; randomfilename/rawhash, CreateNew, traversal/reparse checks và authorization trước read. Ảnh5MBdecode+PNGencode, TXT/DOCX/XLSX10MB với strictvalidation. **PDF bị từ chối415** do thiếu parser đáng tin; Office phức tạp/cómacro/côngthức/ảnh/linkedcontent cũng bị từ chối. Đây là failclosed được yêu cầu cho phép, không tuyên bố hỗ trợ đầy đủ mọi DOCX/XLSX/PDF.

Validate/save trướcTX; recheck state trongTX. Compensation chỉ file mới unreferenced/knownrollback. Unknowncommitretain để review, không xóa file có thể đang được tham chiếu; no orphanworker. Delete message không xóa physicalfile hay bản copy đã download.

## G. Cursor Pagination

Giữ CursorPagedResult, nextCursor JSONstring. Latest/beforeDESC, afterASC; Take+1; sameconvocursorvalidation. Không Number(longid); BigInt cho compare và stablekeys. ServerallocatesmessageIDunderlockuntilcommit. Model không thêm cột/index.

## H. Read Receipt

Monotonic valid watermark gồm tombstone; servercount excludesown/deleted, acrossarchive/mute. UI chỉ PATCH khi visible/focused và message>=80% visible; nhận event/mở Chat không tự markread. Senderreceipt theo otherLastReadMessageId; không nhầm notificationcount.

## I. Presence và Typing

Registry thread-safe một instance,1024global/8peruser/16joins. Multi-tabonline tới tabcuối; validate expiry/session trước methods/delivery/presence. Typing1sthrottle/3sidle/5sexpire, stoptabkhôngdậpothertab. Không timer/member/message; một providerclock đểUIeditwindow. Presence không chứng minh sẵn sàng khám; idle revokedconnection có thể chờ operation/delivery/presence/expiry mới bị nhận diện.

## J. Transaction và Concurrency

Administration -> Appointment -> existingConversation -> sortedUsers, revalidate sid/quyền sau khóa. Message/member/LastAt/notice cùngTX; commit rồi event, failureSignal khôngrollback. Administration lock rộng hạn chếthroughput. HashExpectedVersion dưới khóa, không SQLRowVersion, timestampeditmonotonic. Unique/FK hiện có là hàngrào cuối; writers ngoài protocol có thể vượt qua bảo đảm service. Xem ChatConcurrencyDesign.md.

## K. API

Đủ18operations/14Swaggerpaths,2controllers, authorizePatientDoctor và resourceguard. Xem [bảng18API](ChatManagementAPI.md). Create/send201/200; prefs/read/delete204; wrongscope404, version/state409, invalid400, oversize413, unsupported415, limit429. Header delete X-Expected-Version. File no-store/nosniff/attachment disposition, không publicURL.

## L. Frontend

/chat, /chat/:conversationId, shared provider theo user+sid, lazyGuest/Admin, Headerbadge và Patient/Doctor menu. Appointment button GETeligibility rồi explicitPOST, NotificationConversation deep link safe. Có các component chuyên trách message/actions/status/attachment/online, reply/info/filter/loading/error/empty/read-only/mobile.

Optimistic Sending/Sent/Failed, retryGUIDgốc, noautomaticmutationreplay. Bounded300messages/5pending/1blob/600reconciliationkeys. Reconnectjoin+RESTrefetchvisible tốiđa10pages và aftercatchup5pages, staleguard/epoch/generation, tombstonekhôngresurrect. Đổiconversation/logout abortrequests/Hub/timers/URL/state; abortkhônghứaserverchưacommit. Không durableoutbox, pendingbịbỏkhi rời cửa sổ.

Notificationtoast suppress khiđangxem đúngchatvisible/focus hoặcconversationmuted; vẫn refreshauthoritative notificationcount. Chatcount riêng.

## M. SOLID và Design Pattern

Repository Pattern/UoW giữ nguyên, mở rộng typedqueries thay vì IQueryable raApplication. Service điều phốiusecase, guard/rules táchquyền/state, neutralfileinterfaces không phụ thuộcASP.NET/Skia. AdapterSignalR/storage/SQLerrorsởInfra/API, optionsvalidated, DI scoped/singletontheolifetime. Không thêmgenericframework/service-locator hoặc persistence abstraction mới chồng lớp.

## N. Testing

| Kiểm tra đã chạy | Kết quả |
|---|---|
| Backend Release build | Thành công,0warning/0error |
| Safe default .NET tests | **524/524**;504UnitTestsnamespace +20metadata/DI hiện có |
| Chat tests mới | **99**cases, khôngSQL |
| Frontend Vitest | **189/189**,23files;38casesmới |
| Frontend productionbuild/lint | Đạt;lint0warning |
| EF has-pending-model-changes | Không thay đổi model |
| Protectedmigration/snapshot/SQLhashes | 18/18khôngđổi |
| Swagger + unauthenticated REST |18operations,18/18trả401 |
| ChatHub negotiate |401khôngtoken,403Originkhôngđượcphép |
| REST access_token query |401, khôngnhậnJWTquery |
| UI mockpreview |Send/mute/archive/bigint, mobile390/desktop1440, khôngoverflow/runtimeerror |

ToQueryString đã bắt và sửa lỗi projection constructor không dịch được filter/order SQL; không chuyển sang tải cả list lên RAM. Test ảnh bắt và sửa SkiaFrameCount0củaảnhJPEGtĩnh. Realtimefake dùng ISingleClientProxy như contract thật. Frontend regression có warning React duplicatekey từ fixtureScheduleManagement cũ; test vẫnpass, lint/buildkhôngwarning. Không che warning này thành Chaterror.

Không chạy SQLintegration hoặc E2E launcher bịguard. Defaulttestfilter loại SQLtests nên0skipped trong524 không có nghĩa SQLtestsđãchạy. Không bật worker/email, không SMTP hoặc tạo account/login fake trênDB. API sandboxidentity có DPAPI/EventLog warnings khi đọc keyring; smoke khôngauth vẫn đạt, không sửa/xóa keyring, không coi là authfullstackđãkiểmchứng.

### 22 luồng manual cho dữ liệu được người dùng cho phép — CHƯA chạy fullstack

1. Patient mở lịch hợp lệ, eligibility không tạo, click tạo201.
2. Doctor mở cùng lịch trả200 và cùngconversation.
3. UnrelatedPatient/Admin truy cập history/file bị chặn.
4. Sai role/missingprofile/accountdisable/lockout bị chặn.
5. Kiểm tra7Appointmentstatuses, existingclosedhistory.
6. Listkeyword/archived/unread/paging/sort/previewtombstone.
7. Sendtext/reply hợp lệ và replyngoàiconvo/deleted.
8. Clickdouble/retrycùngGUID khôngtrùngnotice/message.
9. GUIDkhácpayload/conversation bị409.
10. Editown15phút/noop/staleversion/expired.
11. Deleteowntext/image/file, redactedreply và blockeddownload.
12. Before/aftercursor, ID>2^53, khôngskip khi concurrentcommit.
13. Readvisible/focus/hidden, monotonic vàsenderreceipt.
14. Archive/unarchiveownmember vàunarchivenewreceive.
15. Mute/unmute, noNotice/notoast/backfill, unread/liveChatvẫnđúng.
16. Image5MBsignature/pixel/metadata vàauthorizedblob.
17. TXT/DOCX/XLSXlimits/malformed/external/macro/ZIPbomb,PDF415.
18. Download/retention/reparse/ACL vàcrossmemberaccess.
19. Knownrollbackcompensation vàunknowncommitretain thực.
20. Multi-tabpresence/typing/throttle/disconnect/expiry/revoke.
21. Reconnectoldedit/delete/missednew andlogout/switchcleanup.
22. SQLraceCreateOrGet/send/read/statuschange/noticeatomicity, SMTPkhôngcầnchoChat.

Đểchạy cácluồngcóghi cầnchỉđịnh dữliệu/recipient thử đượcphép. Không tự tạo DBtest hoặc test ghi BookingCareDB để đạttiêuchí.

## O. Database và dung lượng

Đọc SQLlocalhostBookingCareDB:19business tables (loạitrừ __EFMigrationsHistory và sysdiagrams cósẵn),8migration. Conversations/Members/Messages=0trước/sau, Appointments/Reviews/Notifications=0. Index unique/compositeFK hiệncógiữnguyên. Khôngmigration/seed/EnsureCreated/backup/reset/delete.

36databasekiểmthửcũ, tổng2019.25MB, vẫngiữnguyên; khôngtạomới/khôngdọn. Privatechatdirectory chưađượctạo bởi startup/smoke, khôngfileuploadthật. Không package/browser/container mới. Buildartifacts/TRX/docs nhỏ, khôngmedicaldatacopy. BaseJS496.95kB/gzip140.86; ChatProvider9.31/3.47, ChatPage15.36/5.44, messageUtils2.23/1.15, CSS19.38/5.16kB; lazychunkkhôngartificialthreshold.

## P. Hướng dẫn sử dụng

Backend theo launchprofilehttp5000, frontend npm.cmd run dev5173; cấu hình cổng hiện có không đổi. Dùng accountPatient/Doctor và Appointmentđượcphép: chi tiếtlịch -> Chat -> explicitgửi. Lịchđóng chỉxemhistory. Infochoarchive/mute; edit/delete trong15phút; Failedretry giữGUID. ThôngbáoConversation dẫnđúngchat.

Chat dùngRealtime+REST fallback, khôngphảikhámcấpcứu hoặcchỉbáosẵnsàngtưvấn. Notificationworkers/email tiếp tụcfalse; NewMessageđượctạocùngTXnhưng realtimeNotificationHubpublication cầnworkerđượcphép bật; ChatHubdelivery saucommitkhôngphụthuộcworker.

Xem [API](ChatManagementAPI.md), [thiết kế](ChatManagementDesign.md), [file](ChatFileStorageDesign.md), [frontend](FrontendChatManagement.md), [verification](Phase12Verification.txt).

## Q. Thay đổi ở các module trước

Bổ sung phương thức chat ở conversation/message repos nhưng giữ legacy; CursorPagedResult nextcursorJSONstring; UoW thêm evidenceRollbackConfirmed, semanticsAbortcũgiữ. NotificationCreator/interface/templatefactory thêmCreateChat genericNewMessage7/Conversationref/emailNotRequired/dedupMessage:{id}:Received:{recipient}. ChatNoticekhônglộtext/name/file.

SharedHubsecurity exactchatroutesvàfactoryconnectPrivateHub táisửdụngNotification logic; khôngđổiauthcookie/JWTrefresh/CSRFprotocol. apiClientthêmblobparse/cancellation; authReturnUrlthêmchatallowlist. Header/sidebar/Appointmentdetail/Notificationrouting tíchhợpChat. KhôngsửaDomain/schema/enum/index/migrations hoặcAppointmentbusinessstatusrules, chưaAuditLog.

README/Architecture/BusinessRules/Security/TestingGuide/DevelopmentGuide/Roadmap/AGENTS cậpnhật điểmdừng12. Báocáogiaiđoạntrướclàlịchsử.

## R. Quyết định kỹ thuật và giới hạn

Ưu điểm: reusekiếntrúc, authorizationtậptrung, notificationatomic, serverauthorityread/count, noPHIevent, boundedmemory, failclosedfile, migrationkhôngđổi.

Giới hạn: mộtBackendInstance/in-memorypresence, Administrationlockrộng/khôngloadtest, polling/refetchbounded, khôngdurableoutbox, noPDF/Officephứctạp, localstoragekhôngAV/encryption/retention/quota, rawfilehashkhôngthaymalwareanalysis, filesystemTOCTOUcầnACL, orphanuncertainphảireviewmanual, revokeidlekhôngtứcthời, hashversionkhôngRowVersion, originalpayloadsauedit/deletekhôngphụchồisovớiretry, snapshotHTTP/SignalRkhônghứaserializableread.

Cầnngườidùngchỉđịnhdữliệuthử trướckhikiểmchứng SQLwrites/SignalRauthenticated/fileIO/fullstackthật, chínhsáchlưutrữ/retention/khóabảomậtvàdeploymenttrướckhibậtmạngcôngkhai. Chưa có bảo đảm phù hợp triển khai dữ liệu y tế thực tế.

### Đối chiếu50chức năng — triển khai mã nguồn, không phải50fullstacktests

| Mã | Chức năng | Vị trí chính |
|---|---|---|
| CHAT01–02 | Tạo/mở từ Appointment | ConversationService, AppointmentChatButton |
| CHAT03–09 | List/detail/peer/Appointment/search/preview/activity | Repository.Card/Owned/SearchChat, ConversationList, ChatInfoPanel |
| CHAT10–11 | Unread/filter | CountChatUnread, SearchChat, ConversationList |
| CHAT12–15 | Archive/unarchive/mute/unmute | SetPreference, ChatInfoPanel |
| CHAT16–19 | Text/live/history/older | MessageService, ChatHub/sender, MessageList |
| CHAT20–23 | Image/file/preview/download | Validator/private storage, ImageMessage/FileMessage |
| CHAT24–28 | Reply/edit/delete/edited/tombstone | MessageService/ChatRules, ReplyPreview/MessageBubble |
| CHAT29–33 | Sending/Sent/Failed/retry/dedup | ChatContext, MessageStatus, mergeMessages |
| CHAT34–36 | Connect/join/leave | connectChat/useChatConnection, ChatHub |
| CHAT37–39 | Online/offline/typing | registry/sender, OnlineStatus/TypingIndicator |
| CHAT40–43 | Reconnect/sync/list/multi-tab | ChatContext sync/event, shared hub factory, server watermarks |
| CHAT44–46 | Markread/recipientreceipt/sync | MessageService.MarkAsRead, MessageList, MessageStatus |
| CHAT47–50 | Totalunread/notice/badge/navigation | Count, ChatNotificationHandler, ChatUnreadBadge, notificationRoute |

Dừng sau giai đoạn12. Giai đoạn13 cần yêu cầu mới của người dùng.
