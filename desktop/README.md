# Giao diện Windows native

Cửa sổ và trình đọc `DESIGN.md` dùng WPF trên .NET 10. Từ v0.4.0, chỉ vùng **Xem trước** dùng Edge WebView2 để hiển thị `preview.html` ngay cạnh thư viện. Chuyển lại **Tài liệu** để đọc tiếp đúng vị trí cũ. Khi thiếu WebView2 Runtime, vẫn đọc được Markdown và có thể chọn **Mở trong trình duyệt**. Khi không có tệp HTML, vùng xem trước sẽ báo rõ.

## Mở trên máy phát triển

Trong thư mục gốc dự án, chạy:

```powershell
python -m uv sync --locked
dotnet publish desktop/Native.csproj -c Release --no-self-contained -o dist/native-preview
& .\dist\native-preview\Get-Design-Markdown-Native.exe
```

Để build cần Windows x64 và .NET 10 SDK. Khi chạy từ mã nguồn, giữ thư mục xuất ở `dist/native-preview` để ứng dụng tìm thấy `.venv`. Lệnh `gdm ui` vẫn mở giao diện web.

**Bản phát hành:** giải nén cả ZIP rồi mở `Get-Design-Markdown-Native.exe`. Cần .NET Desktop Runtime 10 x64. Bộ phân tích đã đóng gói nằm cạnh nó (`Get-Design-Markdown.exe` và `_internal`); không cần cài Python, không tìm `.venv` khi có bộ phân tích này.

## Luồng sử dụng

- Dán URL, nhấn **Enter**. Tùy chọn ngôn ngữ, trang con và thu thêm bản tối chỉ áp dụng cho lượt chạy này. Các giá trị khác theo cài đặt sẵn của bộ phân tích Python.
- Đọc tiến trình ngay dưới URL, mở chi tiết hoặc hủy. Khi thành công, tài liệu tự mở.
- Trong **Tài liệu**, mở **Mục lục** hoặc sao chép cả văn bản gốc (gồm YAML) bằng **Ctrl+Shift+C**. Chọn **Xem trước** để thử mẫu màu, chữ và thành phần trong HTML. **Tệp và công cụ** vẫn có lệnh mở HTML ngoài ứng dụng, ảnh chụp, thư mục kết quả và Markdown gốc. **Alt+←** quay lại; **Ctrl+L** đưa con trỏ về ô URL.
- Thanh bên trái mở phân tích mới, thư viện (**Ctrl+K**), thư mục kết quả và màu giao diện. Cột giữa lọc tài liệu theo tên hoặc tên miền, chọn một mục để đọc bên phải. Khi cửa sổ hẹp hơn 820 đơn vị, nút thư viện mở danh sách thay cho vùng đọc; chọn một tài liệu để trở lại nội dung.
- Mặc định giao diện theo Windows; nút màu giao diện cho phép chọn sáng hoặc tối trong phiên hiện tại. Nội dung trích xuất được vẽ bằng các khối văn bản, không được thực thi như HTML hoặc XAML.

Mỗi cửa sổ mở một `UiServer` riêng trên loopback tại cổng ngẫu nhiên. Mã phiên chuyển qua pipe riêng, chỉ dùng cho các lệnh API tới tiến trình đó. Khi cửa sổ đóng hoặc dừng đột ngột, EOF trên stdin yêu cầu server dừng. Giữ cửa sổ mở khi xem ảnh hoặc HTML được phục vụ từ server.

Bản native tham khảo [Linear](https://linear.app/) cho màu sắc và kiểu chữ: nền gần đen, các mặt phẳng phân cách bằng đường viền mảnh, nút chính trung tính và nét nhấn chàm cho ô nhập đang chọn. Nếu máy không có Inter, giao diện dùng Segoe UI của Windows. Không tải font, logo hay tài sản của trang tham chiếu. Khung đọc không đổi màu trong các tệp kết quả đã sinh.
