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
    PayrollFormInput.cs               # Bộ lọc Razor và model nhập lương API cũ
    PayrollRequest.cs                 # Dữ liệu JSON dành cho API
  Pages/
    _ViewImports.cshtml               # Namespace và Tag Helpers
    _ViewStart.cshtml                 # Chọn layout dùng chung
    Payroll.cshtml                    # Bảng, bộ lọc, form nhập và xác nhận xóa
    Payroll.cshtml.cs                 # PageModel: GET và các handler POST
    Shared/
      _Layout.cshtml
      _PayrollFilterFields.cshtml
      _PayrollDetails.cshtml
  Controllers/
    EmployeesController.cs
    PayrollController.cs
  wwwroot/
    css/payroll.css
    js/site.js                        # Gợi ý nhân viên, chọn dòng và mở chi tiết
```

## Luồng xử lý bằng C#

1. `GET /` đọc bảng lương công ty đã lưu theo tháng/năm qua `BangLuongBUS.CompanyPayroll`; chọn kỳ không tự tính hoặc ghi DB. Khi chưa có bảng lương, vùng bảng ghi rõ kỳ chưa có dữ liệu.
2. Thanh chức năng có **Thêm / Sửa / Xóa** cùng màu xanh dương, chế độ đang chọn chuyển xanh lá. Không còn nút Tìm kiếm nâng cao trên thanh này. Giao diện Razor giữ trong `Pages/Payroll.cshtml`, xử lý HTTP trong `Payroll.cshtml.cs`, dùng chung BUS/DAO/MyConnection với app. Trong Sửa, chọn một dòng bảng lương đã lưu để mở biểu mẫu cho đúng nhân viên đó; điều chỉnh phụ cấp chức vụ, tiền phạt, lý do và trạng thái rồi bấm Lưu thay đổi. `OnPostEditAsync()` gọi `BangLuongBUS.SuaCaKyAsync()`; BUS tự tính lại thực nhận, giữ nguyên mã/nhân viên/kỳ và chặn ghi đè dữ liệu đã thay đổi.
3. **Thêm** chọn bảng lương tháng/quý/năm. Tháng hiện ô tháng; quý hiện ô quý; năm chỉ hiện năm. Quý/năm cộng các bảng lương tháng đã lưu, không tạo chứng từ lương trùng.
4. **Tính lương toàn công ty** gọi `CompanyPayrollBUS.PreviewAsync()`, tạo mã tạm và các khoản tự tính. Bản tính được giữ trong cache máy chủ 20 phút, gắn với phiên trình duyệt và kỳ lương; chưa ghi database. Dòng thiếu công vẫn hiện, các ô tiền để trống/mờ và có lý do trong chi tiết.
5. **Lưu bảng lương công ty** gọi `SaveCalculatedAsync()` lưu đúng bản tính đang xem. Không nhận các khoản tiền từ trình duyệt. Mã BL thật chỉ được SQL Server cấp khi lưu; bấm lại không tạo trùng. Đổi kỳ hoặc hết hạn phải tính lại.
6. **Xóa** chọn tháng/năm, xem toàn bộ kỳ công ty rồi xác nhận **Có, xóa cả kỳ**. Server giữ danh sách đã xác nhận, BUS/DAO đối chiếu lại trong transaction; dữ liệu thay đổi thì dừng xóa. Công tháng, phụ cấp, khen thưởng và các kỳ khác được giữ.
7. **Tìm kiếm nâng cao** dùng `PayrollSearchBUS` chung với WinForms: từ khóa, trạng thái, tháng/năm/quý, phạt, mã nhân viên, lý do và khoảng tiền, AND/OR/NOT. Tìm nhanh gợi ý mã–tên ngay khi gõ (có hỗ trợ không dấu); chọn gợi ý lọc đúng mã nhân viên. Enter gửi nguyên nội dung, không tự mất chữ.
8. Nhấp đúp dòng hoặc chọn dòng rồi bấm **Xem chi tiết** để xem quý, dự án, ghi chú và các khoản tiền; những trường này không hiện thành cột chính. Excel công ty xuất `.xlsx` có tổng cộng; Excel tìm kiếm xuất `.xls` theo toàn bộ bộ lọc. Dữ liệu cuộn trong bảng; tìm kiếm chia 200 dòng/trang để tránh dựng hàng chục nghìn dòng cùng lúc, vẫn hiển thị tổng số kết quả và xuất đầy đủ.

PageModel xử lý HTTP và dữ liệu hiển thị; công thức lương và quy tắc lưu nằm trong BUS, SQL nằm trong DAO. Các khoản tiền chỉ đọc. Lưu sử dụng đúng bản tính tạm thay vì âm thầm tính lại theo dữ liệu mới. Tiền xử lý bằng `decimal`, hiển thị tiếng Việt; server bind số theo `en-US`.

Razor tự tạo và kiểm tra token chống giả mạo cho POST; lưu/xóa xong chuyển hướng GET. Server kiểm tra phiên, chế độ, kỳ và bản tạm. Cache nằm trong bộ nhớ: khởi động lại web hoặc hết 20 phút thì bản chưa lưu hết hạn. Các thao tác qua form và liên kết vẫn hoạt động khi tắt JavaScript; JS bổ sung gợi ý nhân viên, đổi kỳ và popup chi tiết.

## Cấu hình và chạy

Từ thư mục solution, dùng database có khóa chuỗi như `NV001`, `CCT001`, `BL001` và dữ liệu chấm công tháng:

```powershell
$env:HRM_CONNECTION_STRING = 'Server=.\SQL0405;Database=HumanResourceManagement;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet run --project Web --launch-profile Web
```

Mở `http://localhost:5080/`. Thay SQL Server instance nếu máy dùng tên khác. Có thể đặt `ConnectionStrings__HumanResourceManagement`; nếu có cả hai thì `HRM_CONNECTION_STRING` được ưu tiên. Giữ cấu hình kết nối riêng trên từng máy.

Trong Visual Studio chọn `Web` làm Startup Project, profile `Web`. `GUI` vẫn chạy WinForms riêng. Web giữ thanh công cụ và bảng chiếm chiều cao còn lại; dữ liệu cuộn trong bảng.

Kiểm tra luồng HTTP tính/lưu/xóa trên database SQL thử riêng (tên sinh từ GUID, tự xóa khi xong; không dùng database thật):

```powershell
dotnet build Web/Web.csproj --output tmp/web-check
$env:HRM_TEST_SQL_SERVER = '.\SQL0405'
dotnet run --project tests/HumanResourceManagement.WebTests -- tmp/web-check/Web.dll
```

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
