# Cấu trúc mã nguồn

## Backend ASP.NET Core

Luồng xử lý: `Controller → Application Service → nghiệp vụ → interface Repository → SQL Server`.

| Vị trí | Trách nhiệm |
| --- | --- |
| `backend/Program.cs` | Đăng ký dependency injection, cấu hình host, middleware lỗi/bảo vệ API, lệnh maintenance và SPA fallback. |
| `backend/Controllers/` | Sáu controller cho health, auth, data, admin, export và AI; đọc request, đặt cookie, trả JSON hoặc DOCX. |
| `backend/Controllers/ApiRequestBody.cs` | Đọc JSON object với giới hạn 2 MB, giữ nguyên thông báo lỗi của API cũ. |
| `backend/Services/` | Điều phối từng thao tác và commit transaction sau khi nghiệp vụ hoàn tất. AI và DOCX xác thực trước khi thực hiện. |
| `backend/Auth.cs` | Nghiệp vụ tài khoản, mật khẩu, phiên đăng nhập và kiểm tra quyền; gọi repository qua interface. |
| `backend/Storage.cs` | Kiểm tra dữ liệu bản nháp, thiết lập, danh mục công khai và trường đánh dấu. |
| `backend/Management.cs` | Nghiệp vụ quản trị mẫu, phiên bản, thẻ, đơn vị, tài khoản và audit. |
| `backend/Bundle.cs` | Kiểm tra và xử lý gói nhập/xuất nội dung công khai; dùng chung cho HTTP và CLI. |
| `backend/Repositories/I*Repository.cs` | Các phương thức persistence có tên theo mục đích: Accounts, Templates, Catalog, State, Audit, LoginThrottle. Không nhận SQL từ tầng nghiệp vụ. |
| `backend/Repositories/Sql*Repository.cs` | SQL có tham số, ánh xạ thao tác persistence và thứ tự khóa hiện có. |
| `backend/Repositories/IUnitOfWork.cs` | Interface transaction dùng chung và factory mở transaction cho mỗi thao tác. |
| `backend/Db.cs` | Hiện thực Unit of Work trên SqlClient, giữ kết nối và transaction Serializable; helper SQL mức thấp dùng bởi repository và CLI bảo trì. |

Mỗi lần `IUnitOfWorkFactory.Create()` tạo một kết nối và transaction riêng. Các repository trong cùng Unit of Work chia sẻ transaction, nên cập nhật mẫu, lịch sử, audit và thay đổi danh mục vẫn commit hoặc rollback cùng nhau. Dispose khi chưa commit sẽ rollback qua SqlTransaction. Không đăng ký một kết nối SQL dùng chung cho nhiều request.

Giới hạn đăng nhập có transaction riêng trước transaction nghiệp vụ. `SqlLoginThrottleRepository` giữ tham số khóa `char(64)` và chỉ thử lại lỗi deadlock SQL 1205 tối đa năm lần bằng transaction mới; không thử lại lỗi quyền hoặc lỗi validation.

Các route và hợp đồng FE giữ nguyên:

| Route | Phương thức | Controller |
| --- | --- | --- |
| `/api/health` | GET | HealthController |
| `/api/auth` | GET, POST | AuthenticationController |
| `/api/data` | GET, POST | WorkspaceController |
| `/api/admin` | GET, POST | AdministrationController |
| `/api/export` | POST | DocumentExportController |
| `/api/ai` | POST | AiController |

Controller dùng bộ đọc JSON hiện có thay cho model binding tự động, để body rỗng, JSON lỗi hoặc JSON không phải object tiếp tục trả `{ "error": "..." }` qua middleware. Middleware vẫn kiểm tra origin, tunnel guard, content type, giới hạn dữ liệu và gắn `no-store`/`nosniff`. Cookie phiên và header `X-Account-ID` giữ nguyên.

CLI `--initialize`, `--create-admin`, `--import-content`, `--export-content`, `--restore-private`, `--verify-private` được giữ. Các thao tác phục hồi/đối chiếu schema cần SQL mức thấp vẫn ở `Maintenance.cs`; đây là công cụ ngoại tuyến, không phải API nghiệp vụ.

### Thêm hoặc sửa chức năng

1. Thêm phương thức có tên cụ thể vào interface repository nếu cần dữ liệu mới.
2. Viết SQL có tham số trong implementation `Sql*Repository`; giữ các thao tác liên quan trong cùng Unit of Work.
3. Thực hiện validation và phân quyền trong nghiệp vụ, điều phối commit ở application service.
4. Controller chỉ xử lý giao thức HTTP. Không truy vấn SQL từ controller hoặc application service.
5. Build bằng `dotnet build -c Release --no-restore` trong `backend`; chạy kiểm thử HTTP trên database QA riêng trước khi bàn giao.

Tham khảo ý tưởng phân tách interface và infrastructure từ [dotnet-architecture/eShopOnWeb](https://github.com/dotnet-architecture/eShopOnWeb) (MIT). Không sao chép mã, không đưa EF Core hoặc dependency mới vào dự án; tiếp tục dùng SqlClient và schema hiện có.

## Frontend React/TypeScript

Luồng gọi: `Component → phương thức API theo chức năng → HTTP client → Controller`.

| Vị trí | Trách nhiệm |
| --- | --- |
| `frontend/src/api/client.ts` | Transport chung: JSON, cookie, header tài khoản, timeout và lỗi phiên. |
| `frontend/src/api/auth.ts` | Đọc phiên, đăng nhập, đăng ký, đổi mật khẩu, đăng xuất và logout keepalive. |
| `frontend/src/api/data.ts` | Đọc dữ liệu, lưu bản nháp, thiết lập và hồ sơ. |
| `frontend/src/api/admin.ts` | Quản trị mẫu, lịch sử, thẻ, đơn vị, tài khoản và nhập/xuất nội dung. |
| `frontend/src/api/ai.ts` | Soạn và rà soát bằng AI. |
| `frontend/src/api/export.ts` | Xuất và tải tài liệu DOCX. |
| `frontend/src/ui-utils.ts` | Helper giao diện: chuẩn hóa tìm kiếm, nhãn vai trò và cấp xử lý. |
| `frontend/src/api.ts` | Export tương thích với cấu trúc trước; component dùng module chức năng trực tiếp. |

Component gọi các phương thức như `authApi.login`, `adminApi.updateTemplate`; route và payload giao thức nằm trong module API. Khi bổ sung thao tác, khai báo input/output tại module chức năng trước rồi gọi từ component. Giữ hàng đợi lưu hiện có trong giao diện, để việc tách transport không làm thay đổi thứ tự lưu.
