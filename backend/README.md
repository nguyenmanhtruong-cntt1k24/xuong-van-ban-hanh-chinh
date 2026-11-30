# Backend ASP.NET Core .NET 10

Backend C# độc lập, không gọi Python để xử lý API. SQL Server dùng EF Core cho Entity/Migration và SqlClient cho các thao tác ghi/khóa giao dịch; xuất DOCX dùng Open XML SDK. Giữ contract JSON và dữ liệu 12 bảng hiện hữu, Entity/property đặt tên tiếng Anh và ánh xạ rõ trong DbContext. Không có mật khẩu quản trị mặc định. Khi khởi động web, ứng dụng chỉ kết nối khi nhận yêu cầu và không tự tạo bảng hoặc sửa database.

Xem [cấu trúc Controller → IService/Service → IRepository/Repository](../ARCHITECTURE.md) và [giải thích DefaultConnection, Entity, DbContext, Migration](../DATABASE.md). File `appsettings.Example.json` là cấu hình minh họa cho người nhận source; app dùng cấu hình môi trường của chính máy chạy.

## Chạy tại máy

Yêu cầu .NET SDK 10.0.401 hoặc bản vá tương thích và SQL Server 2016 trở lên. Trong PowerShell tại thư mục này:

```powershell
$env:ConnectionStrings__DefaultConnection='Server=localhost\SQL2025;Database=TEN_DATABASE;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;Connect Timeout=8'
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet restore
dotnet run -- --urls http://127.0.0.1:5080
```

`TrustServerCertificate=true` chỉ dành cho SQL Server tự ký tại máy. Máy chủ thật cần chứng thư hợp lệ, `TrustServerCertificate=false`, tài khoản ứng dụng tối thiểu quyền và bí mật truyền bằng biến môi trường hoặc kho bí mật. Không đặt chuỗi kết nối vào frontend hoặc Git. `DATABASE_URL` của Neon không được backend này dùng.

Chạy React Vite cổng 5173 với proxy `/api` về 5080. API dùng cookie HttpOnly `xuong_phien`, SameSite Strict. Mỗi API dữ liệu cần `X-Account-ID` khớp tài khoản trong cookie. Không cần header này cho đọc phiên hiện tại và đăng nhập/đăng ký/đăng xuất.

## Cài dữ liệu và tài khoản bằng CLI

Các lệnh dưới đây chỉ chạy khi người vận hành gọi tường minh; web không chạy chúng tự động.

```powershell
# Database đích đã được tạo riêng, không dùng database sản xuất để thử.
dotnet run -- --initialize
# --migrate là tên lệnh chính; --initialize là bí danh tương thích.
dotnet run -- --migrate
dotnet run -- --import-content ../database/content-seed.json
dotnet run -- --create-admin
dotnet run -- --export-content ../private/noi-dung-moi.json
```

`--initialize`/`--migrate` chạy EF Core Migrations trên database đã tồn tại. Database chưa có bảng nghiệp vụ được tạo schema; database đủ 12 bảng legacy chỉ ghi baseline khi cột/kiểu/khóa/constraint khớp; schema thiếu hoặc lệch bị từ chối thay vì tự chắp vá. Chỉ cần chạy một trong hai lệnh, không cần chạy cả hai. `--import-content` thêm ID còn thiếu, giữ toàn bộ mẫu đang có. `--create-admin` hỏi tên đăng nhập, họ tên và mật khẩu hai lần, không hiện mật khẩu trên terminal tương tác. Không đưa mật khẩu vào tham số lệnh. `--export-content` chỉ ghi đường dẫn mới, từ chối ghi đè file.

Khôi phục bản sao riêng tư đầy đủ (SQL Server cũ hoặc bản xuất Neon tương thích):

```powershell
# Chuỗi kết nối tạm chỉ master để tạo database mới.
$env:ConnectionStrings__DefaultConnection='Server=localhost\SQL2025;Database=master;Integrated Security=true;Encrypt=true;TrustServerCertificate=true'
dotnet run -- --restore-private ../private/BAN-SAO-RIENG.zip DatabaseMoiChuaTonTai
# Sau khôi phục, chuyển cấu hình sang database mới để đối chiếu.
$env:ConnectionStrings__DefaultConnection='Server=localhost\SQL2025;Database=DatabaseMoiChuaTonTai;Integrated Security=true;Encrypt=true;TrustServerCertificate=true'
dotnet run -- --verify-private ../private/BAN-SAO-RIENG.zip
```

Chỉ nhận `sqlserver-logical-private-v1` với 12 bảng đầy đủ, bảo toàn ID, băm mật khẩu PBKDF2 và thời gian datetime2. Từ chối database đã tồn tại, database đang cấu hình và database hệ thống. Mọi phiên đăng nhập được thu hồi tại đích; người dùng đăng nhập lại bằng mật khẩu cũ. Sau khi nhập dữ liệu, CLI nhận schema legacy vào baseline EF và áp dụng migration còn chờ. Bảng `__EFMigrationsHistory` không thuộc snapshot nghiệp vụ phiên bản 1. `--verify-private` chỉ đọc, đối chiếu từng dòng/cột (trừ cờ thu hồi phiên theo thiết kế). Nếu restore thất bại sau CREATE DATABASE, database mới có thể còn lại trống hoặc đã nhập; không tự xóa nó hoặc thử ghi đè. Chọn tên mới sau khi chẩn đoán.

Không đưa ZIP riêng tư vào `wwwroot`, frontend, gói công khai hoặc Git. Bản SQL local trước đây có thể cũ hơn Neon hiện đang phục vụ website; cần bản xuất nhất quán mới nhất trước chuyển dữ liệu. Không tự động đổi website đang chạy hoặc đồng bộ hai chiều.

## API

| Đường dẫn | Phương thức | Chức năng |
| --- | --- | --- |
| `/api/health` | GET | Kiểm tra kết nối và đủ 12 bảng; 503 khi chưa sẵn sàng |
| `/api/auth` | GET/POST | Phiên hiện tại; register/login/logout/password |
| `/api/data` | GET/POST | Mẫu công khai, danh mục đơn vị, tùy chọn, bản nháp riêng theo tài khoản |
| `/api/admin` | GET/POST | Quản lý mẫu/phiên bản/thùng rác/thẻ/đơn vị/tài khoản/nhật ký |
| `/api/export` | POST | DOCX A4, Times New Roman 13, khối tiêu đề/bảng/chữ ký/bản sao |
| `/api/ai` | POST | Soạn/rà soát qua OpenAI hoặc Gemini; khóa chỉ dùng cho yêu cầu hiện tại |

`/api/admin` giữ các `kind` cũ, bổ sung `export-content` trả `{saved:true,bundle:{format:1,templates,tags,units}}`, `import-content` nhận `{kind:'import-content',bundle:...}` và trả `{saved:true,inserted,skipped}`. Hai thao tác này chỉ quản trị viên dùng được. Mỗi thay đổi quản trị có kiểm tra quyền tại database, khóa giao dịch và ghi lịch sử/nhật ký theo hành vi gốc. Chỉnh sửa mẫu dùng `expectedVersion`; xung đột trả 400 với yêu cầu tải lại. Khôi phục mẫu/phiên bản luôn ẩn để duyệt trước khi phát hành.

Bộ giới hạn đăng nhập dùng khóa băm tham số đúng kiểu `char(64)` và giao dịch riêng đã commit trước kiểm tra mật khẩu. Nếu SQL Server chọn giao dịch này làm deadlock victim (mã 1205), chỉ giao dịch giới hạn bị rollback mới được thử lại, tối đa 5 lần với khoảng chờ tăng và jitter; không tăng ngưỡng, không đếm hai lần, không thử lại lỗi tùy ý hoặc thao tác quản trị. Log máy chủ chỉ ghi mã SQL khi yêu cầu thất bại, không ghi SQL, dữ liệu tài khoản hoặc chuỗi kết nối.

## Host thực tế

Publish bằng `dotnet publish -c Release`. Đặt React `dist` vào `wwwroot` của bản publish; web chỉ phục vụ tài nguyên trong `wwwroot`, không phục vụ file C#/SQL/cấu hình nguồn. Cấu hình `AllowedHosts` bằng hostname thật và `Urls` theo máy chủ/container. Tắt Development trên host thật.

HTTPS trực tiếp: cookie tự thêm Secure. Khi TLS kết thúc ở reverse proxy, cấu hình danh sách IP proxy chính xác `ReverseProxy__KnownProxies__0`, `ReverseProxy__KnownProxies__1`...; proxy phải gửi `X-Forwarded-Proto: https`, giữ Host gốc, và chặn truy cập trực tiếp backend từ bên ngoài. Mặc định bỏ qua forwarded headers; không tin tưởng proxy bất kỳ. Chỉ 1 hop được chấp nhận. Không bật `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` vì biến này có thể mở rộng trust ngoài cấu hình. Origin POST phải trùng nguồn website; Development cho phép thêm đúng localhost/127.0.0.1 cổng 5173 hoặc 4173. Không có CORS wildcard.

## Kiểm chứng và tham khảo

Đã build SDK 10.0.401 (Debug/Release, 0 warning/error), restore bản sao Neon vào database mới và đối chiếu toàn bộ 12 bảng/454 bản ghi (104 mẫu, 4 tài khoản, 3 nháp; 39 phiên bị thu hồi). Kiểm thử HTTP độc lập được agent reviewer thực hiện và báo cáo riêng trong thư mục verification. AI thật chưa được gọi nếu chưa có khóa nhà cung cấp; không phát sinh cuộc gọi trả phí trong kiểm thử.

Đã đối chiếu cách làm với [dotnet/eShop](https://github.com/dotnet/eShop), [dotnet/SqlClient](https://github.com/dotnet/SqlClient) và [Open XML SDK](https://github.com/dotnet/Open-XML-SDK). Hai thư viện sử dụng theo package MIT, không sao chép mã ứng dụng từ các repo tham khảo. Port hành vi dựa trên mã Python gốc của dự án.

Phụ thuộc `System.Security.Cryptography.Pkcs` được ghim trực tiếp 10.0.14 để thay bản 9.0.11 kéo theo từ SqlClient, theo hai advisory chính thức [GHSA-2fmv-rv2c-59x7](https://github.com/dotnet/runtime/security/advisories/GHSA-2fmv-rv2c-59x7) và [GHSA-846f-f764-76mx](https://github.com/dotnet/runtime/security/advisories/GHSA-846f-f764-76mx). `dotnet restore` và `dotnet list package --vulnerable --include-transitive --no-restore` đã chạy với mạng: không có package dễ bị tổn thương theo nguồn NuGet tại thời điểm kiểm tra. Không tắt NuGet audit.
