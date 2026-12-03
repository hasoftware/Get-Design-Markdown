## Xem trước thiết kế ngay trong ứng dụng Windows

Mở một kết quả trong thư viện, rồi chọn **Xem trước** để xem `preview.html`: bảng màu, mẫu chữ và các thành phần đã đo. Chọn **Tài liệu** để quay lại đúng đoạn `DESIGN.md` đang đọc. Có thể dùng ngay với kết quả đã lưu có `preview.html`, không phải phân tích lại.

### Tải và chạy

1. Tải **Get-Design-Markdown-0.4.0-windows-x64.zip** ở phần Assets, giải nén toàn bộ vào một thư mục mới. Giữ cả hai tệp `.exe`, các DLL và thư mục `_internal` cạnh nhau.
2. Mở **Get-Design-Markdown-Native.exe** (icon xanh). Bản native cần [.NET Desktop Runtime 10 x64](https://dotnet.microsoft.com/download/dotnet/10.0); không cần Python hoặc API key.
3. Chỉ chế độ **Xem trước** cần [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). Nếu thiếu Runtime, vẫn đọc được Markdown và có thể chọn **Mở trong trình duyệt**. `Get-Design-Markdown.exe` vẫn cung cấp giao diện web thay thế.

Các tệp `.exe` chưa ký số. Nếu Windows hiển thị SmartScreen, hãy kiểm tra nguồn tải và đối chiếu SHA-256 ở phần Assets. Wheel và sdist dành cho Python 3.11+. Không thay đổi CLI, định dạng tệp kết quả hay dữ liệu đã lưu.
