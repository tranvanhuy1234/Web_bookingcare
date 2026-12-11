> Chính sách kiểm thử hiện tại: [TestingGuide.md](TestingGuide.md). Các kết quả SQL/E2E và hướng dẫn môi trường test trong tài liệu này là lịch sử; không tạo DB test, không chạy migration/test ghi lên DB chính.

# Frontend Specialty Management

Giữ React JavaScript/Vite/Router/Fetch và CSS mint/trắng, không thêm package.

## Routes và component

MainLayout có /specialties và /specialties/:slug public, Header thêm Chuyên khoa. HomePage dùng SpecialtySection với Public API pageSize8/NameASC, không endpoint riêng hoặc dữ liệu hard-code. Lỗi section không làm hỏng toàn HomePage.

AdminLayout/RoleRoute dùng /admin/specialties và /admin/specialties/:id; sidebar/breadcrumb thêm Chuyên khoa, không kích hoạt module chưa có.

SpecialtyCard + SpecialtyImage có ảnh mặc định/ảnh lỗi, tên wrap, link Slug, count từ server; không nút đặt lịch hoặc thông báo slot trống. Grid/card3:2, chi tiết giữ ảnh đầy đủ bằng object-fit contain. Description plain JSX/white-space pre-wrap, không dangerouslySetInnerHTML.

SpecialtiesPage dùng SpecialtyFilters/List/Pagination, loading/empty/error. SpecialtyDetailPage đọc useParams, public404 có trang thông báo rõ, không dùng Admin DTO.

ManageSpecialtiesPage có bảng/count tổng và active/status/ngày, filter/sort/page và action theo trạng thái. AdminSpecialtyDetailPage trình bày flat DTO, hình ảnh và action, không profile/y tế hoặc lịch khám chi tiết.

## Form/partial success

SpecialtyFormModal dùng chung create/edit thay hai bản sao logic. Controlled Name/Description, giới hạn100/2000, counter, slug preview minh họa hoặc slug hiện tại readonly, ảnh tùy chọn. Server mới quyết định slug cuối.

Lưu thông tin trước rồi upload riêng. Khi create/update thành công nhưng upload fail: giữ persisted Id, báo rõ phần thông tin đã lưu, khóa field thông tin; lần bấm thử lại chỉ upload, không create/update lại. Cho phép mở detail của bản ghi đã lưu. Không tự xóa Specialty để “bù” lỗi ảnh. Close/reload sau khi xử lý phù hợp, không đóng mất thông báo partial success.

SpecialtyImageUploader có size/extension validation sơ bộ, preview ObjectURL/revoke khi thay/unmount, ref guard chống gửi trùng, FormData không tự Content-Type; chỉ đổi dữ liệu sau backend success. Remove dùng ConfirmDialog; trạng thái request/biz409 được giữ trên dialog.

SpecialtyActions reuse ConfirmDialog/Modal, không thông báo xóa vĩnh viễn; delete giữ ảnh/lịch sử. Deleted chỉ có detail/restore; restore inactive, activate riêng. List fetch full detail trước edit để không ghi đè Description bằng dữ liệu summary thiếu trường.

## Hooks và API

specialtyService.js dùng apiClient hiện có, public không auth/refresh riêng; admin auth:true dùng cơ chế Bearer/single-flight/401 đã có. Không tự retry mutation khi lỗi mạng. Các GET hỗ trợ AbortSignal.

useSpecialties/useAdminSpecialties chia sẻ implementation query, useSpecialtyDetail phân biệt Public Slug/Admin Id. useDebounce400ms chỉ keyword; filter/sort/page-size reset trang1, page không delay. AbortController + signal check ngăn response cũ ghi state; cleanup Strict Mode/unmount. Không phân trang/filter toàn dữ liệu ở client.

Pagination component mở rộng itemLabel mặc định tài khoản, chuyên khoa truyền “chuyên khoa”, giữ behavior User Management. Không tạo component common trùng. Hình ảnh resolve về API origin cho env tuyệt đối; Vite proxy /uploads/specialties khi dùng /api.

## Kiểm thử

Vitest/RTL: card/count/fallback, status, filter, form/update whitelist/slug, partial success upload retry và invalid file; bộ cũ tiếp tục chạy. Playwright: admin CRUD/image, guest homepage/detail/search/mobile, stable Slug, doctor guard với fixture chỉ test DB, restore/activate, image replace/remove, Patient403 và register không xác minh Email. Không mock API cho E2E. Bằng chứng cuối tại Phase6Report.md.

