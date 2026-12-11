# Database BookingCare

BookingCareDB sử dụng SQL Server, EF Core Code First 10.0.15. Migration trong backend/BookingCare.Infrastructure/Migrations là nguồn chuẩn. BookingCareDB.sql là script idempotent sinh từ tám migration, không phải schema viết tay.

Có 19 bảng nghiệp vụ và một bảng kỹ thuật __EFMigrationsHistory. Chỉ seed ba Role: Admin, Doctor, Patient.

Chạy từ thư mục gốc sau khi cấu hình đúng SQL Server local và ConnectionStrings:DefaultConnection:
```powershell
dotnet tool restore
dotnet ef database update --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API
```

Hoặc mở BookingCareDB.sql trong SSMS, chọn đúng database đích BookingCareDB đã được tạo/rà soát và kiểm tra script trước khi Execute. Script không chứa USE/CREATE DATABASE để tránh chọn nhầm đích; EF CLI có thể tạo database khi có quyền. Không chạy lên production hoặc instance chưa xác định.

Sinh lại script:
```powershell
dotnet ef migrations script --idempotent --project backend/BookingCare.Infrastructure --startup-project backend/BookingCare.API --output database/BookingCareDB.sql
```

Xem ../docs/DatabaseDesign.md, ../docs/ERD.md, ../docs/BusinessRules.md và ../README.md. Không xóa migration đã áp dụng, không drop database hoặc tự migrate mỗi lần khởi động API.
