XƯỞNG SOẠN VĂN BẢN HÀNH CHÍNH

KHỞI CHẠY
1. Nhấp đúp start.bat trong thư mục web-thuc-hanh.
2. Mở http://localhost:8001 (khác bản cũ ở cổng 8000).
3. Giữ cửa sổ máy chủ mở. Ctrl+C để dừng.
Hoặc mở terminal tại đây và chạy: python server.py
Yêu cầu Python 3.10 trên Windows, thư viện python-docx đã cài trong vendor.
Nếu đổi phiên bản Python/máy, cài lại bằng:
python -m pip install --target vendor --upgrade python-docx

CÁCH DÙNG
- Chọn vai trò, mảng việc hoặc tìm trong 101 câu lệnh.
- Bấm Soạn văn bản trên thẻ cần dùng.
- Điền thông tin và bấm Tạo từ mẫu đã điền.
- Chỉnh sửa bản thảo, kiểm tra ô trống, lưu nháp hoặc tải Word.
- Bản nháp lưu trong trình duyệt theo mã mẫu; mở lại mẫu để tiếp tục.
- Muốn dùng AI: bấm Kết nối AI, chọn OpenAI hoặc Gemini, nhập tên model
  và API key hợp lệ trong tài khoản nhà cung cấp. Bấm Áp dụng kết nối,
  rồi Soạn bằng AI hoặc Rà soát bằng AI.
- API key chỉ giữ trong bộ nhớ trang/máy chủ trong lúc yêu cầu, không ghi
  vào localStorage hay tệp. Tải lại trang cần nhập lại kết nối.
- Nội dung được gửi đến nhà cung cấp đã chọn khi bấm nút AI.

XUẤT WORD
- Bản từ mẫu chưa sửa: giữ bảng và các khối bố cục của mẫu.
- Bản đã sửa hoặc AI soạn: xuất nội dung ô biên tập thành đoạn văn.
- Khổ A4, Times New Roman 13pt; lề trái 3cm, phải 1,5cm, trên/dưới 2cm.
- Mẫu nguồn là bố cục minh họa rút gọn, còn các ô […] và nội dung mẫu.
  Cần hoàn thiện bản thảo và kiểm tra trước khi sử dụng chính thức.
- Kiểm tra ô trống chỉ dò [NỘI DUNG] và {{biến}}, không kết luận pháp lý.

KIỂM TRA ĐÃ CHẠY
- Cú pháp JavaScript/Python; biểu mẫu, lưu/khôi phục nháp, tải DOCX.
- Xuất và đọc lại đủ 101 mẫu bằng python-docx.
- Nội dung chỉnh sửa được xuất ra DOCX đúng đường xử lý văn bản thuần.
- Giao diện 390px không tràn ngang trong màn hình soạn thảo.
- Luồng AI soạn/rà soát được kiểm tra bằng phản hồi giả lập.
- API AI trả lỗi rõ ràng khi thiếu thông tin kết nối.
- Chưa gọi nhà cung cấp AI thật vì chưa có API key.

THAM KHẢO MÃ NGUỒN MỞ
https://github.com/python-openxml/python-docx
https://github.com/openai/openai-python
https://github.com/Amberg/DocxTemplater

Bản cũ tại thư mục cha được giữ nguyên. Không cần mở index.html trực tiếp;
hãy dùng server.py để chức năng xuất Word và AI hoạt động.

TRIỂN KHAI VERCEL
- api/index.py dùng chung Handler với server.py.
- requirements.txt để Vercel cài python-docx cho Linux/Python 3.12.
- build.mjs chuẩn bị public/ chỉ chứa giao diện; vercel.json định tuyến API.
- Không đưa vendor, .env, bản Word kiểm thử hay tệp truyền triển khai lên Git.
