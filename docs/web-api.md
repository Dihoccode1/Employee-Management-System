# ASP.NET Core Razor Pages và Web API

Project `Web` dùng .NET 10 và cách tổ chức Razor Pages tương tự mẫu `Web_CSharp`: giao diện `.cshtml`, xử lý bằng C# trong `.cshtml.cs`, layout dùng chung trong `Pages/Shared`. Web chỉ có **một trang bảng lương**, dùng cùng BUS, DAO, MyConnection và SQL Server với WinForms.

## Cấu trúc

```text
Web/
  Web.csproj
  Program.cs                         # Đăng ký Razor Pages, API và middleware
  appsettings.json
  Web.http                           # Request kiểm tra API riêng
  Properties/launchSettings.json
  Configuration/
    DatabaseSettings.cs
    ConfigurationNotes.txt
  Extensions/ServiceCollectionExtensions.cs
  Models/
    PayrollFormInput.cs               # Ô nhập và bộ lọc của trang Razor
    PayrollRequest.cs                 # Dữ liệu JSON dành cho API
  Pages/
    _ViewImports.cshtml               # Namespace và Tag Helpers
    _ViewStart.cshtml                 # Chọn layout dùng chung
    Payroll.cshtml                    # Bảng, bộ lọc, form nhập và xác nhận xóa
    Payroll.cshtml.cs                 # PageModel: GET và các handler POST
    Shared/
      _Layout.cshtml
      _PayrollFilterFields.cshtml
  Controllers/
    EmployeesController.cs
    PayrollController.cs
  wwwroot/
    css/payroll.css
    js/site.js                        # Chọn dòng, tự gửi tìm nhanh bằng GET; không gọi API
```

## Luồng xử lý bằng C#

1. `GET /` → `OnGetAsync()` gọi `PayrollService` nạp bảng lương và chấm công tháng.
2. Thanh **Thêm / Sửa / Xóa / Tìm kiếm nâng cao** dùng chung màu xanh dương; chế độ đang chọn chuyển xanh lá. Mỗi chế độ thay đổi vùng thao tác bên dưới như app WinForms.
3. **Thêm** mở form rỗng và mã `BL…` xem trước, chỉ đọc; SQL Server tự sinh mã thực tế khi lưu. **Sửa** yêu cầu chọn dòng rồi bấm **Lưu thay đổi**. Lưu bản ghi mới thành công sẽ làm mới form và lấy mã kế tiếp.
4. **Tính lương** gửi POST đến `OnPostPreviewAsync`, gọi BUS để tính thử, chưa ghi dữ liệu.
5. **Xóa** khóa ô nhập, yêu cầu chọn dòng rồi bấm **Xác nhận xóa** để gọi `OnPostConfirmDeleteAsync`. Chỉ **Có, xóa bản ghi** mới gọi `OnPostDeleteAsync`.
6. Chế độ **Tìm kiếm nâng cao** thay thế vùng nhập và nút lưu bằng từ khóa, so sánh, lương thực nhận, cách khớp và loại trừ như app. Bỏ trống mức lương để không giới hạn. Tìm nhanh tách riêng khỏi bộ lọc nâng cao; C# dùng SalarySearch trong BUS để lọc hai bước trên ArrayList, giống WinForms. Nhấn Enter hoặc ngừng gõ 450ms để gửi GET tìm nhanh.

PageModel xử lý HTTP và dữ liệu hiển thị; công thức lương và quy tắc lưu nằm trong BUS, SQL nằm trong DAO. Các khoản tự tính chỉ đọc; BUS tính lại từ nhân viên, chấm công tháng, phụ cấp và thưởng hiện tại khi lưu. Tiền xử lý bằng `decimal`, hiển thị tiếng Việt. HTML `number` gửi dấu chấm thập phân; server bind theo `en-US` để tránh đọc sai số tiền.

Razor tự tạo và kiểm tra token chống giả mạo cho form POST. Sau khi lưu/xóa, POST chuyển hướng về GET để F5 không gửi lại lệnh. Lỗi hiển thị trên form; lỗi kỹ thuật ghi log server. Server kiểm tra chế độ để không lưu ở chế độ Xóa hoặc Tìm kiếm. Thêm/sửa/xóa, tính lương và tìm kiếm vẫn hoạt động khi tắt JavaScript; `site.js` bổ sung bấm dòng để chọn trong Sửa/Xóa và tự gửi GET tìm nhanh.

## Cấu hình và chạy

Từ thư mục solution, dùng database có khóa chuỗi như `NV001`, `CCT001`, `BL001` và dữ liệu chấm công tháng:

```powershell
$env:HRM_CONNECTION_STRING = 'Server=.\SQL0405;Database=HumanResourceManagement;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet run --project Web --launch-profile Web
```

Mở `http://localhost:5080/`. Thay SQL Server instance nếu máy dùng tên khác. Có thể đặt `ConnectionStrings__HumanResourceManagement`; nếu có cả hai thì `HRM_CONNECTION_STRING` được ưu tiên. Giữ cấu hình kết nối riêng trên từng máy.

Trong Visual Studio chọn `Web` làm Startup Project, profile `Web`. `GUI` vẫn chạy WinForms riêng. Web giữ thanh công cụ, vùng nhập hai cột và bảng chiếm chiều cao còn lại; bảng tự cuộn khi có nhiều dữ liệu.

## API còn phục vụ riêng

Giao diện Razor gọi BUS trực tiếp qua PageModel. Các endpoint JSON giữ tương thích với Web API đã có:

| Đường dẫn | Kết quả |
|---|---|
| `GET /` | Trang Razor bảng lương duy nhất |
| `GET /index.html` | Chuyển về `/` |
| `GET /pages/SalaryInformation/Payroll/` | Chuyển về `/` |
| `GET /health` | Trạng thái tiến trình, không kiểm tra SQL |
| `GET /api/employees` | Danh sách nhân viên |
| `GET /api/payroll` | Danh sách bảng lương |
| `GET /api/payroll/monthly-attendance` | Chấm công tháng |
| `POST /api/payroll/preview` | Tính thử |
| `POST /api/payroll` | Tính lại và thêm bảng lương |
| `PUT /api/payroll/{id}` | Tính lại và cập nhật |
| `DELETE /api/payroll/{id}` | Xóa bảng lương |

JSON tạo/cập nhật/tính thử:

```json
{
  "monthlyAttendanceId": "CCT001",
  "positionAllowance": 500000,
  "penalty": 0,
  "status": "Chờ chi trả"
}
```

Chưa cấu hình SQL Server: Razor hiển thị thông báo cấu hình; API dữ liệu trả HTTP 503. Chuyển sang Razor Pages không tạo database mới hoặc đổi cấu trúc bảng.
