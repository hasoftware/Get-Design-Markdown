## Get Design Markdown 0.3.0

Bản này bổ sung giao diện Windows native (WPF) với icon **Tập thẻ thiết kế** màu xanh dương. Thanh công cụ, thư viện có tìm kiếm và trình đọc DESIGN.md dùng chung bộ phân tích với CLI. Có thể xem tiến trình, hủy, sao chép tài liệu, mở ảnh chụp và bản xem trước ngay từ cửa sổ. Giao diện web cũng đã được làm mới.

### Tải và chạy trên Windows x64

1. Tải **Get-Design-Markdown-0.3.0-windows-x64.zip** bên dưới và giải nén **toàn bộ** vào một thư mục mới.
2. Mở **Get-Design-Markdown-Native.exe** (icon xanh). Không cần mã nguồn, Python, `.venv` hay API key. Nếu Windows yêu cầu, cài [.NET Desktop Runtime 10 x64](https://dotnet.microsoft.com/download/dotnet/10.0) của Microsoft rồi mở lại.
3. Nếu không muốn cài .NET 10, **Get-Design-Markdown.exe** trong cùng thư mục vẫn mở giao diện web như trước. Giữ cả hai file exe và thư mục `_internal` cạnh nhau. Edge/Chrome có sẵn trên máy được dùng để đọc trang nguồn; không gói Chromium trong file ZIP.

Các file `.exe` chưa ký số. Nếu gặp SmartScreen, chỉ tiếp tục sau khi đã kiểm tra file tải từ đúng Release này. Phần **Assets** trên GitHub cung cấp digest SHA-256 để đối chiếu. Bản wheel và sdist dành cho người dùng Python 3.11+; định dạng DESIGN.md không thay đổi.
