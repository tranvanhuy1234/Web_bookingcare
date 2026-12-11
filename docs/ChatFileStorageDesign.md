# Private file storage — Chat

IChatAttachmentValidator và IChatFileStorageService thuộc Application; ChatAttachmentValidator/LocalChatFileStorageService ở Infrastructure. API chuyển IFormFile thành stream trung lập, không đưa ASP.NET hoặc Skia vào Application. Không thêm package.

## Chính sách

- JPG/JPEG/PNG/WEBP tối đa5MB: MIME/ext khớp, Skia decode toàn bộ một ảnh tĩnh (codec FrameCount0 hoặc1), kiểm tra format/pixel<=12triệu/chiều<=12000; encode lại PNG để loại metadata và payload nối đuôi, output<=5MB.
- TXT tối đa10MB: UTF-8 strict, không NUL/control ngoài CR/LF/TAB, không markup mở đầu. Không inline HTML.
- DOCX/XLSX tối đa10MB: chỉ OpenXML XML/rels đơn giản. ZIP<=256entries, mỗi XML<=2MB, tổng giải nén<=30MB, ratio<=100 (ngưỡng nhỏ1024bytes); không duplicate/path traversal. XML DTD prohibited/XmlResolver=null. Kiểm tra package/content-types/mainpart/rootnamespace, mọi relationship target phải nội bộ và có part thật. Không macro/VBA/OLE/embedded binary/ảnh/liên kết ngoài/hyperlink/fields/formulas. Một số tài liệu Office hợp lệ phức tạp sẽ bị từ chối.
- **PDF bị từ chối415**: không có parser đáng tin sẵn trong dự án để đánh giá embedded action/script. Không giả kiểm tra an toàn bằng header %PDF.
- Chỉ đúng một file/message, không caption cùng attachment ở giai đoạn này; retry giữ GUID/file gốc. Declared length/MIME không được tin, kiểm tra số byte thực và chữ ký/cấu trúc.
- Không coi kiểm tra trên là antivirus, malware scan hoặc chứng nhận dữ liệu y tế.

## Lưu và tải

Chat:PrivateStoragePath mặc định storage/private/chat dưới API content root, dedicated directory ngoài wwwroot, uploads, avatar và specialty directories, không overlap ancestor/descendant. Validate startup không tạo thư mục. File tham chiếu {conversationId}/{randomGuidN}_{rawSHA256}.ext, lưu CreateNew, không overwrite, không tên người dùng trong physical filename. Random path không thay authorization.

Resolve chỉ chấp nhận grammar chính xác, fullpath phải nằm dưới root; chặn reparse points ở ancestor/final khi khởi tạo, save, read, delete. FileShare.Read khi stream. Không expose static middleware cho storage. File IO vẫn có TOCTOU/ACL boundary: cần chặn tài khoản khác tạo symlink/reparse hoặc sửa private directory; chưa kiểm chứng tấn công filesystem thật. Không tự gọi xóa/dọn thư mục tồn tại.

Download kiểm tra tài khoản, role, owner/member, conversation và message cùng scope, message chưa deleted, rồi mới mở stream. no-store, nosniff, Content-Disposition attachment, không range. UI ảnh fetch Authorization blob, tối đa một preview; revoke objectURL và abort khi đổi ảnh/conversation/logout. Tài liệu chỉ download sau click; không Office/PDF iframe. Không truyền access_token ở URL.

## Compensation

Validate và save file trước transaction để không giữ SQL lock lúc decode/IO. Trong transaction recheck quyền, session, state, reply và GUID. Nếu phát hiện retry thắng trước, file random mới không dùng được xóa sau transaction; file cũ không thay.

Nếu lỗi, chỉ xóa file mới khi UoW xác nhận rollback trước khi attempt commit và cleanup thành công. Commit đã attempt/mất phản hồi/rollback cleanup không rõ: giữ file để tránh xóa attachment của message có thể đã commit, log loại lỗi, không log nội dung/token/path. UoW.RollbackConfirmed mặc địnhfalse cho implementation không biết kết quả; Infrastructure ghi bằng chứng cụ thể. Lỗi save phần file mới chỉ cleanup file do chính lần save đã CreateNew.

Không có worker dọn orphan; thu hồi chỉ soft delete DB, file vẫn còn trên đĩa và không tải được qua API. Sao lưu, retention, encryption at rest, quota và dọn file cần chính sách/cho phép riêng. Các bản sao đã tải xuống không thể thu hồi.

Tests chỉ stream/memoryZIP/ảnh8x8 và path constructor/fake storage. Chưa upload/download vào storage thật hoặc kiểm thử bảo mật file toàn diện.
