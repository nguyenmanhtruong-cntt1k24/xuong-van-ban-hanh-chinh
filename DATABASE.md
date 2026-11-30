# DefaultConnection và SQL Server

## Chuỗi kết nối dùng ở đâu?

`DefaultConnection` là **tên cấu hình**, không phải tên database. Giá trị nằm ở `ConnectionStrings:DefaultConnection` trong cấu hình ASP.NET Core. Biến môi trường tương ứng là `ConnectionStrings__DefaultConnection` (hai dấu gạch dưới thay dấu `:`).

Luồng đọc cấu hình:

1. ASP.NET Core nạp `backend/appsettings.json`, file theo environment, rồi biến môi trường; biến môi trường ghi đè giá trị trong JSON.
2. `backend/Data/SqlServerConfiguration.cs` lấy `GetConnectionString("DefaultConnection")`, kiểm tra có `Server` và `Database`.
3. Khi xử lý API, `Db` mở `SqlConnection` và transaction Serializable. `ApplicationDbContext` dùng **cùng kết nối và transaction**, ánh xạ các dòng SQL thành Entity. Repository dùng Entity để trả dữ liệu cho nghiệp vụ; Service commit khi toàn bộ thao tác thành công.
4. Khi người vận hành gọi `--migrate`, `SchemaMigrator` đọc cùng chuỗi kết nối để chạy EF Core Migrations. Khởi động web không tự tạo database hoặc chạy migration.

`backend/appsettings.json` cố ý để chuỗi rỗng nhằm tránh kết nối nhầm database trên máy người nhận. Xem cấu hình minh họa tại `backend/appsettings.Example.json`; file Example không được tự động nạp. Không đặt chuỗi kết nối trong React hoặc commit mật khẩu thật lên GitHub.

## Ví dụ Windows Authentication tại máy phát triển

Tạo database mới trong SQL Server Management Studio bằng tài khoản có quyền tạo database:

```sql
CREATE DATABASE [VanBanDevelopment];
```

Trong PowerShell, từ thư mục `migration-dotnet`:

```powershell
# Thay SQLEXPRESS bằng instance SQL Server trên máy của bạn.
$env:ConnectionStrings__DefaultConnection = 'Server=localhost\SQLEXPRESS;Database=VanBanDevelopment;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet restore backend/VanBan.Api.csproj
dotnet run --project backend -- --migrate
dotnet run --project backend -- --import-content database/content-seed.json
dotnet run --project backend -- --create-admin
dotnet run --project backend -- --urls http://127.0.0.1:5080
```

Chỉ import seed nếu gói có `database/content-seed.json`. Gói chỉ code có thể không kèm nội dung mẫu. `--create-admin` hỏi mật khẩu qua terminal, không có tài khoản/mật khẩu mặc định.

| Thành phần | Ý nghĩa |
| --- | --- |
| `Server=localhost\SQLEXPRESS` | Máy chủ và instance SQL Server. Default instance có thể chỉ là `localhost`; máy chủ TCP thường là `tcp:ten-may-chu,1433`. |
| `Database=VanBanDevelopment` | Database nghiệp vụ đã được tạo; không phải database hệ thống `master`. |
| `Integrated Security=True` | Đăng nhập SQL bằng tài khoản Windows đang chạy backend. Chạy bằng Windows Service/IIS cần cấp quyền cho chính tài khoản dịch vụ đó. |
| `Encrypt=True` | Mã hóa kết nối SQL qua TLS. |
| `TrustServerCertificate=True` | Chấp nhận chứng chỉ tự ký cho môi trường local. Host thật dùng chứng chỉ hợp lệ và đặt `False`. |

Nếu dùng SQL Authentication, giá trị có dạng `Server=tcp:sql.example.com,1433;Database=VanBan;User ID=vanban_app;Password=<secret>;Encrypt=True;TrustServerCertificate=False`. Dấu `<secret>` là chỗ minh họa, không phải mật khẩu thực. Cấp chuỗi thật qua secret manager hoặc biến môi trường của host; không ghi vào source. Không kết hợp `Integrated Security=True` với `User ID`/`Password` khi muốn dùng SQL Authentication.

Tài khoản chạy web chỉ cần quyền đọc/ghi dữ liệu nghiệp vụ. Tài khoản chạy migration cần quyền thay đổi schema và bảng lịch sử. Tách hai quyền trên môi trường triển khai. Backend không dùng `DATABASE_URL` của Neon/PostgreSQL.

## Entity, DbContext và Migration

- `backend/Entities/`: 12 Entity tên tiếng Anh, ví dụ `UserAccount`, `DocumentTemplate`, `DocumentDraft`.
- `backend/Data/ApplicationDbContext.cs`: ánh xạ rõ Entity/property tiếng Anh tới bảng/cột SQL cũ, ví dụ `UserAccount.Username` → `dbo.TaiKhoan.TenDangNhap`. Tên vật lý cũ được giữ để bảo toàn dữ liệu và bản sao lưu; không đổi hợp đồng API hoặc giá trị vai trò đã lưu.
- `backend/Migrations/`: migration `InitialSchema`, Designer và model snapshot được sinh bằng `dotnet ef migrations add InitialSchema`; không phải class rỗng đặt tên Migration. Migration tạo đầy đủ khóa, quan hệ, unique index, default và CHECK JSON.
- `backend/Data/SchemaMigrator.cs`: lệnh vận hành có kiểm tra trước khi đưa database legacy vào lịch sử EF.

`--initialize` hiện là bí danh của `--migrate`. Database đích phải tồn tại; CLI không tự tạo database từ một tên có thể gõ nhầm và từ chối các database hệ thống `master`, `model`, `msdb`, `tempdb`.

| Trạng thái database | Hành vi `--migrate` |
| --- | --- |
| Chưa có bảng nghiệp vụ | EF tạo đủ schema và ghi `dbo.__EFMigrationsHistory`. |
| Có đủ 12 bảng legacy, chưa có lịch sử EF | Kiểm tra cột/kiểu/độ dài/null/identity/default/collation được cấu hình, PK, unique key, FK và CHECK. Chỉ khi khớp mới ghi baseline; giữ nguyên mọi dòng nghiệp vụ. |
| Chỉ có một phần bảng hoặc schema khác | Từ chối, không tự sửa và không ghi baseline. Cần đối chiếu schema trên bản sao trước. |
| Đã có lịch sử EF của source này | Chỉ áp dụng migration còn chờ; chạy lại không áp dụng migration hai lần. |
| Lịch sử chứa migration lạ | Từ chối để tránh đưa source cũ vào database mới hơn. |

Với database đang sử dụng, sao lưu và thử lệnh trên bản sao trước khi chuyển phiên bản. Không chạy `dotnet ef database update` trực tiếp để nhận một database legacy chưa có lịch sử: EF sẽ cố tạo lại bảng. Dùng `--migrate` để thực hiện đối chiếu/baseline trước. Không chạy migration hạ phiên bản hoặc `database drop` trong quy trình này.

Bản sao logic `sqlserver-logical-private-v1` vẫn gồm 12 bảng nghiệp vụ; không kèm lịch sử EF. `--restore-private` chỉ khôi phục vào database mới chưa tồn tại, thu hồi phiên ở đích rồi đối chiếu schema/ghi baseline migration. `--verify-private` tiếp tục đối chiếu từng dòng/cột của 12 bảng. `backup-online-private.ps1` loại riêng `__EFMigrationsHistory` khỏi snapshot.

## Khi sửa schema lần sau

Từ thư mục `backend`, đặt biến môi trường tới **database phát triển**, rồi:

```powershell
dotnet tool restore
dotnet ef migrations add AddYourFeature --output-dir Migrations --namespace VanBan.Migrations
dotnet ef migrations has-pending-model-changes
dotnet ef migrations script --idempotent --output ../database/review-next-migration.sql
# Đọc SQL sinh ra, kiểm thử trên bản sao trước khi áp dụng.
dotnet run -- --migrate
```

Tool `dotnet-ef`, EF Core SQL Server và Design đều được ghim 10.0.14. Cập nhật Entity và mapping cùng migration; không sửa migration đã được áp dụng hoặc chỉ sửa `schema.sql`. `schema.sql` được giữ làm định dạng bootstrap legacy cho công cụ khôi phục phiên bản 1, không thay thế lịch sử EF khi phát triển mới.

**Lưu ý database legacy đã nhận baseline:** constraint/index do `schema.sql` tạo có thể mang tên tự sinh khác tên trong EF InitialSchema. Baseline kiểm tra cấu trúc và giữ tên hiện hữu. Migration tương lai có thao tác đổi/xóa constraint hoặc index phải được review trên cả database tạo mới bằng EF và bản sao legacy; điều chỉnh migration bằng SQL tra tên thực tế từ `sys.*`, hoặc thực hiện bước chuẩn hóa tên đã review trên bản sao trước. Không giả định mọi migration tự sinh sau này có thể áp dụng nguyên trạng lên legacy chỉ vì đã ghi baseline.

## Khi kết nối không thành công

- Kiểm tra đúng máy chủ/instance, dịch vụ SQL Server đã chạy và database đã tồn tại.
- Kiểm tra tài khoản Windows/SQL được cấp quyền vào database. Kết nối được SSMS bằng tài khoản khác không chứng minh backend có quyền.
- Nếu dùng máy chủ khác, kiểm tra TCP port/firewall và chứng chỉ TLS.
- `/api/health` trả 503 nếu chưa cấu hình/kết nối được hoặc thiếu bảng; API không gửi chuỗi kết nối/mật khẩu về frontend.

## Tài liệu đã đối chiếu

- [Microsoft: Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures).
- [Microsoft: EF Core SQL Server provider](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/).
- [Microsoft: EF Core Migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/).
- [Microsoft: chia sẻ transaction giữa EF và ADO.NET](https://learn.microsoft.com/en-us/ef/core/saving/transactions).
- [Microsoft: Configuration trong ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0).
- [dotnet/eShop: OrderingContext](https://github.com/dotnet/eShop/blob/main/src/Ordering.Infrastructure/OrderingContext.cs): tham khảo cách tách Entity, DbContext và migration; không sao chép mã.
