# SQL Server

`schema.sql` giữ schema bootstrap legacy gồm 12 bảng, khóa chính/ngoại và CHECK JSON để khôi phục snapshot `sqlserver-logical-private-v1`. Entity/property C# dùng tên tiếng Anh, ánh xạ tường minh tới tên bảng/cột hiện hữu trong `backend/Data/ApplicationDbContext.cs` để giữ dữ liệu và tương thích backup.

Khởi tạo/cập nhật thông thường dùng backend CLI `--migrate` (`--initialize` là bí danh), chạy **EF Core Migrations** trong `backend/Migrations/` trên database riêng đã tạo. Database legacy đủ schema được kiểm tra trước khi ghi baseline; schema thiếu/lệch bị từ chối. Không sửa `schema.sql` thay cho việc tạo migration mới. Xem [DATABASE.md](../DATABASE.md) về `DefaultConnection` và quy trình migration. Dùng `--restore-private` nếu chuyển đầy đủ tài khoản, bản nháp và lịch sử từ bản sao riêng tư: CLI tự tạo database mới chưa tồn tại, nhập dữ liệu rồi nhận baseline EF.

Schema tương thích cấu trúc SQL Server sau các migration 02–08 của dự án cũ. Với database cũ đã đủ các cột `DaXoa`, `DangSuDung`, `SoPhienBan` và 12 bảng, backend có thể kết nối trực tiếp, nhưng chỉ thực hiện trên bản sao trong khi kiểm thử. SQL Server local cũ không chứa tự động các cập nhật sau khi website chuyển sang Neon. Phải xuất bản sao mới nhất từ Neon và đối chiếu dữ liệu trước chuyển hệ thống thật.

Bản nội dung `content-seed.json` nếu đi cùng gói chỉ chứa mẫu, thẻ và đơn vị, không có tài khoản/bản nháp/phiên. Import chỉ thêm mẫu chưa có. Bản sao `RIENG-TU-*.zip` không thuộc gói mã nguồn công khai. Xem [hướng dẫn backend](../backend/README.md) cho các lệnh khôi phục/đối chiếu/tạo quản trị và cấu hình chứng thư kết nối.

Không có script DROP DATABASE hoặc xóa file tự động. Database QA và database restore thử được giữ lại để kiểm chứng.
