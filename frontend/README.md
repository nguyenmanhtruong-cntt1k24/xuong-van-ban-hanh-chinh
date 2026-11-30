# Frontend React

## Tổ chức phương thức gọi API

- `src/api/client.ts`: transport dùng chung, cookie cùng nguồn, `X-Account-ID`, timeout 90 giây và sự kiện kết thúc phiên. Thông báo xung đột quản trị vẫn được giữ tại form thay vì đăng xuất.
- `src/api/auth.ts`: `current`, `login`, `register`, `logout`, `changePassword`, `logoutOnPageExit`; logout khi ẩn/đóng trang giữ `keepalive` như trước.
- `src/api/data.ts`: tải snapshot và lưu từng khóa trạng thái; hàng đợi lưu tuần tự và cache theo tài khoản vẫn nằm ở `main.tsx`.
- `src/api/admin.ts`: các phương thức riêng cho mẫu, lịch sử/khôi phục, thẻ, đơn vị, tài khoản và nhập/xuất thư viện. Component truyền thao tác vào hàm quản lý trạng thái lưu; không tự dựng `kind` hoặc URL.
- `src/api/ai.ts` và `src/api/export.ts`: yêu cầu AI có kiểu chế độ rõ ràng và xuất Word trả `Blob`.
- `src/ui-utils.ts`: nhãn vai trò, chuẩn hóa tìm kiếm và tải file; tách khỏi lớp HTTP. `src/api.ts` giữ export tương thích cho mã cũ.

Component chỉ gọi phương thức theo chức năng; đường dẫn và payload giao thức tập trung trong các module `api/`. Không thay đổi contract của backend.

Nếu esbuild bị giới hạn quyền đọc thư mục cha trên Windows, sau `npm.cmd run typecheck` có thể build bằng `npm.cmd exec vite -- build --configLoader runner`; không cần đổi dependency hoặc cấu hình sản phẩm.

React + TypeScript, Vite và Tailwind CSS. Toàn bộ giao diện render và quản lý trạng thái bằng React; không nhúng ứng dụng DOM cũ. Bộ nhận diện trường thuần JavaScript trong `src/template-fields.js` được tái sử dụng từ dự án để giữ các quy tắc và vị trí UTF-16.

## Chạy

```powershell
npm.cmd ci
npm.cmd run dev
```

Truy cập http://127.0.0.1:5173. API mặc định chuyển tiếp đến http://127.0.0.1:5080. Để kiểm thử với backend riêng:

```powershell
$env:API_PROXY_TARGET = 'http://127.0.0.1:5081'
npm.cmd run dev -- --port 5174
```

```powershell
npm.cmd run typecheck
npm.cmd run build
```

`dist` là đầu ra tĩnh để backend ASP.NET Core phục vụ cùng nguồn. Các lệnh dev/preview chỉ bind loopback. Không để trình duyệt kết nối thẳng SQL Server; cookie và API sử dụng cùng nguồn qua proxy.

## Chức năng

- Đăng ký, đăng nhập, đổi mật khẩu; quyền người dùng/biên tập/quản trị. Giữ hành vi kết thúc phiên khi trang bị ẩn/đóng của bản cũ.
- Tìm mẫu, lọc nhiều thẻ (khớp tất cả), nhiều đơn vị (khớp ít nhất một), vai trò sử dụng và yêu thích. Cơ quan, đơn vị soạn thảo và vai trò được lưu theo tài khoản.
- Điền trường tự nhận diện, tạo bản thảo, giữ các chỉnh sửa trực tiếp, lưu/khôi phục nháp, kiểm tra ô trống, xem bố cục và tải Word.
- AI OpenAI/Gemini: API key chỉ giữ trong state của cửa sổ soạn thảo; không lưu vào localStorage, bản nháp hoặc SQL.
- Quản trị mẫu, phiên bản, khôi phục, thẻ, đơn vị, tài khoản, nhật ký và gói nội dung JSON. Có kiểm tra xung đột phiên bản bằng `expectedVersion`.
- Xác nhận trường điền, giữ nguyên văn bản và đánh dấu đoạn đã chọn bằng nút hoặc Ctrl+B; áp dụng quy tắc tương thích bản cũ.
- Cache/hàng đợi localStorage riêng theo tài khoản; kết nối lại để đồng bộ khi API hoạt động. Không chứa mật khẩu hoặc API key.

## Tham khảo

Đối chiếu cách tích hợp từ [Vite React TypeScript template](https://github.com/vitejs/vite/tree/main/packages/create-vite/template-react-ts) và [Tailwind Vite plugin](https://github.com/tailwindlabs/tailwindcss/tree/main/packages/%40tailwindcss-vite). Mã giao diện được viết cho dự án; không sao chép mã từ các ví dụ bên ngoài. Logo và bộ nhận diện trường lấy từ nguồn hiện có của người dùng.

Kiểm thử với API giả lập không chứng minh tích hợp SQL/nhà cung cấp AI; cần chạy kiểm thử độc lập với backend và database thử. Không sử dụng database production để ghi dữ liệu kiểm thử.

## Giữ giao diện cũ

Giao diện dùng lại palette, phông chữ và stylesheet của bản `web-thuc-hanh`: masthead navy, điểm nhấn brass, bộ lọc chip, danh mục hai cột, form đăng nhập một thẻ, sidebar quản trị và form soạn thảo hai cột. Các stylesheet gốc nằm trong `src/legacy`; `compat.css` chỉ điều chỉnh việc dùng lại trong các component React. Literata và Be Vietnam Pro tải từ Google Fonts như bản cũ; khi không có mạng sử dụng phông dự phòng.
