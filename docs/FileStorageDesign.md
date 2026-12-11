# File Storage và avatar

IFileStorageService ở Application có UploadAsync(FileUploadRequest) và DeleteAsync(url). FileUploadRequest chỉ gồm Stream, FileName và Length; caller sở hữu Stream. FileUploadResult trả URL công khai, không đường dẫn vật lý. LocalFileStorageService ở Infrastructure triển khai; UserService không biết filesystem hoặc SkiaSharp.

## Dependency và giấy phép

Chỉ thêm một package trực tiếp: SkiaSharp 4.159.0 (native assets Windows/macOS là dependency). Giấy phép MIT: https://github.com/mono/SkiaSharp/blob/main/LICENSE.md. Thư viện SixLabors từng được đánh giá nhưng đã gỡ hoàn toàn vì bản cũ có advisory và bản mới yêu cầu khóa giấy phép Release. Không né cơ chế giấy phép.

Bản hiện tại kiểm thử trên Windows x64. Linux cần native assets phù hợp và kiểm thử triển khai riêng, chưa được xác minh. Không thay framework hoặc EF.

## Options

Section FileStorage trong API/appsettings.json:
```json
{
  "AvatarDirectory":"wwwroot/uploads/avatars",
  "PublicBasePath":"/uploads/avatars",
  "MaxFileSizeBytes":5242880,
  "AllowedExtensions":[".jpg",".jpeg",".png",".webp"],
  "MaxAvatarWidth":512,
  "MaxAvatarHeight":512,
  "MaximumInputPixels":20000000
}
```

Directory là đường dẫn tương đối content root, phải nằm bên trong content root. Cấu hình không được nới quá 5 MiB, 512×512 và 40 triệu pixel; mặc định 20 triệu pixel. Giới hạn mỗi chiều đầu vào 12000. Process phải có quyền ghi vào thư mục; ảnh thật bị Git ignore, chỉ giữ .gitkeep.

PublicBasePath mặc định dùng đồng bộ với frontend/Vite. Nếu thay public route, cần cập nhật resolver URL và reverse proxy frontend tương ứng. Không dùng thư mục này cho hồ sơ y tế, tài liệu/chat riêng tư.

## Validation và chuẩn hóa

1. Kiểm tra Length >0 và <=5 MiB.
2. Từ chối slash/backslash/colon trong filename; không dùng filename làm server path.
3. Kiểm tra đuôi JPG/JPEG/PNG/WEBP theo allowlist.
4. Đọc Stream có đếm byte thực, không tin Length hoặc Content-Type.
5. SKCodec xác định format, phải khớp extension; kiểm tra width/height/pixel trước cấp phát decode.
6. Decode frame đầu thành RGBA, chỉ nhận kết quả Success, từ chối ảnh hỏng/giả mạo.
7. Resize giữ tỷ lệ, không phóng lớn, tối đa 512×512.
8. Encode PNG từ pixels, không copy EXIF/GPS/XMP/ICC/animation gốc.
9. Tên GUID N + .png, FileMode.CreateNew, không overwrite.

SVG, executable và định dạng khác trả 415. Nội dung MIME khai báo sai không ảnh hưởng quyết định decode. Ảnh có EXIF orientation không được bảo toàn metadata; bản hiện tại không áp dụng phép xoay từ EXIF, người dùng nên tải ảnh có hướng pixels đúng. Đây là giới hạn trình bày, không bỏ qua validation.

## Transaction và xử lý lỗi

Upload giữ khóa tài khoản giai đoạn 4 trong explicit SQL transaction từ đọc avatar cũ đến lưu avatar mới/commit. Các upload đồng thời được tuần tự hóa theo thứ tự lấy khóa; request đến sau không bảo đảm được xử lý sau nếu mạng/SQL lên lịch khác. UI chặn gửi trùng trong cùng thao tác. Không dùng “thời gian click” ở client để quyết định phiên bản.

Sau commit mới dọn file cũ, kiểm tra không còn Users nào tham chiếu URL (kể cả user đã xóa mềm). URL mới luôn ngẫu nhiên và client không thể gán URL tùy ý nên request khác không thể tái sử dụng file cũ trong lúc cleanup.

Nếu SaveChanges thất bại và rollback được xác định: dọn file mới, giữ ảnh cũ. Nếu commit/rollback có kết quả không chắc chắn: giữ file mới, ghi cảnh báo tối thiểu để đối soát; không xóa file có khả năng đang được tham chiếu. Nếu SQL commit thành công nhưng cleanup cũ lỗi: response vẫn thành công, DB giữ URL mới, cảnh báo kỹ thuật; không giả rollback.

Delete avatar: khóa User, AvatarUrl=null, Save/Commit rồi dọn URL cũ. Idempotent nếu null. Storage chỉ xóa URL đúng prefix và GUID.png, bỏ qua URL ngoài phạm vi/ảnh mặc định/traversal. Không có API nhận URL xóa tùy ý.

Không có tác vụ tự dọn orphan định kỳ ở giai đoạn này; có thể còn file khi process chết giữa write/commit hoặc commit outcome unknown. Đối soát vận hành cần so DB từ scope mới, giữ thời gian an toàn trước xóa. Không tự thêm Hangfire/Cloud Storage.

## Phục vụ công khai

Chỉ PhysicalFileProvider của thư mục avatar, whitelist MIME PNG và tên GUID.png, nosniff, không directory browsing. File không tồn tại trong prefix trả 404 công khai. Cache tối đa 1 ngày; URL mỗi lần upload khác nhau. Ảnh đã cache bởi trình duyệt/CDN có thể còn sau xóa. Người biết URL có thể truy cập ảnh; không coi đây là dữ liệu riêng tư hoặc cơ chế xóa dữ liệu cá nhân hoàn toàn.

Có thể thay LocalFileStorageService bằng implementation cloud tương lai nhưng phải giữ contract validation/URL/cleanup; chưa tích hợp nhà cung cấp nào.


## Bổ sung giai đoạn6 — ảnh chuyên khoa

Tái sử dụng LocalFileStorageService/SkiaSharp, không package hoặc hệ thống storage mới. FileUploadRequest thêm FileCategory (Avatar mặc định, Specialty do server chọn); IFileStorageService thêm DeleteAsync(url,category,ct), contract cũ giữ nguyên cho avatar.

FileStorageOptions thêm:
```json
{
  "SpecialtyDirectory":"wwwroot/uploads/specialties",
  "SpecialtyPublicBasePath":"/uploads/specialties",
  "SpecialtyMaxFileSizeBytes":5242880,
  "SpecialtyAllowedExtensions":[".jpg",".jpeg",".png",".webp"],
  "SpecialtyMaxWidth":1200,
  "SpecialtyMaxHeight":800
}
```
MaximumInputPixels dùng chung mặc định20 triệu, mỗi chiều input<=12000. Avatar vẫn512×512. Cấu hình path tương đối content root, category không do client truyền. Hai root/public prefix riêng; delete Specialty không xóa avatar/default/external URL. Static provider whitelist GUID.png/PNG, missing404/nosniff, không directory browsing. Ảnh người dùng Git ignore, chỉ giữ .gitkeep.

Decode bytes/format thật, kiểm tra extension/pixel/size, encode PNG không copy metadata hoặc animation; giữ tỷ lệ, không phóng lớn. CSS card3:2 chỉ là trình bày, không cắt nội dung của file lưu. Giới hạn EXIF orientation và native Linux của implementation cũ vẫn còn.

SpecialtyService giữ SQL lock BookingCare:Specialty:{id} cùng mọi update/state/image, đọc tracking sau khóa. Commit trước dọn ảnh cũ, kiểm tra không còn Specialty nào tham chiếu URL. URL mới GUID không tái sử dụng, client không gán ImageUrl tùy ý. Save fail/rollback xác định dọn mới, giữ cũ; commit outcome unknown giữ file để đối soát; cleanup sau commit lỗi giữ URL mới/log an toàn. Không giả rollback filesystem/SQL hoặc triển khai background cleanup.

Soft-delete giữ ImageUrl/file để restore; remove/replace chỉ record chưa xóa. Create/Update metadata và Upload tách request; lỗi ảnh không tự xóa record hoặc lặp create. Tests SQL/backend và E2E đã chạy lại toàn bộ avatar cũ, cùng specialty upload/replace/remove/concurrent-delete/compensation. Xem Phase6Report.md.
