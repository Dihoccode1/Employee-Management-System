# ASP.NET Core Razor Pages và Web API

Project `API` dùng SDK Web và target .NET 10 từ `Directory.Build.props`. Project tham chiếu BUS và DTO, tái sử dụng DAO và SQL Server thông qua BUS. Không tạo thêm lớp nghiệp vụ hoặc database riêng cho web.

## Cấu trúc

```text
src/API/
  API.csproj
  Program.cs
  appsettings.json
  API.http
  Properties/
    launchSettings.json
  Configuration/
    DatabaseSettings.cs
  Extensions/
    ServiceCollectionExtensions.cs
  Models/
    EmployeeDirectoryItem.cs
    PayrollRequest.cs
  Pages/
    Index.cshtml              # Danh bạ nhân viên tại /
    Index.cshtml.cs           # Tìm kiếm, lọc và đọc dữ liệu qua EmployeeService
  Controllers/
    HumanResources/
      Employees/EmployeesController.cs
      Departments/
      Positions/
      Contracts/
    ProjectManagement/
      Projects/
      ProjectDetails/
      Tasks/
      Assignments/
    SalaryInformation/
      MonthlyAttendance/
      Attendance/
      AttendanceStatuses/
      Payroll/PayrollController.cs
      SeniorityAllowanceRules/
      EmployeeSeniorityAllowances/
      EmployeeRewards/
      RewardRules/
    Statistics/
    Settings/
    ImportExport/
    Reporting/
  wwwroot/
    payroll.html              # Giao diện bảng lương hiện có
    css/
      employees.css
      payroll.css
    js/
      payroll.js
      services/payroll-api.js
```

Trang `/` là Razor Page danh bạ nhân viên. Nhân viên có thể tìm theo mã, họ tên, phòng ban hoặc chức vụ; lọc theo phòng ban và trạng thái. Trang chỉ render mã, tên, phòng ban, chức vụ, ngày vào làm và trạng thái. Lương, ngày sinh, số điện thoại và email không được gửi ra giao diện danh bạ. Giao diện bảng lương hiện có vẫn được phục vụ tại `/payroll.html`.

## Luồng dữ liệu

1. Trình duyệt mở `/`; `Pages/Index.cshtml` hiển thị giao diện danh bạ.
2. `Pages/Index.cshtml.cs` nhận từ khóa/bộ lọc và gọi `EmployeeService.GetAllAsync`.
3. `EmployeeService` chuyển yêu cầu xuống `EmployeeDao` để đọc SQL Server.
4. PageModel chỉ đưa các trường danh bạ cần hiển thị vào Razor; nội dung được Razor encode khi render.

Trang bảng lương cũ tại `/payroll.html` vẫn dùng `payroll-api.js` gọi `GET /api/payroll` và `GET /api/payroll/monthly-attendance`. `PayrollController` gọi `SalaryInformationService`; BUS/DAO xử lý dữ liệu và trả JSON cho trình duyệt.

Controller nhận request, mã HTTP và trả dữ liệu; quy tắc nghiệp vụ tiếp tục viết trong BUS, truy vấn SQL trong DAO. Razor Pages và JavaScript không kết nối trực tiếp database.

## Cấu hình và chạy

Chạy script SQL của dự án trước khi tải bảng lương. Tại thư mục solution:

```powershell
$env:HRM_CONNECTION_STRING = 'Server=localhost;Database=HumanResourceManagement;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet run --project src/API
```

Mở `http://localhost:5080` để dùng danh bạ hoặc `http://localhost:5080/payroll.html` để mở bảng lương. Thay tên server bằng instance SQL Server đang dùng. Cấu hình chứng chỉ trong ví dụ dành cho phát triển cục bộ.

API cũng nhận `ConnectionStrings__HumanResourceManagement` theo cấu hình ASP.NET Core. Nếu có cả hai, `HRM_CONNECTION_STRING` được ưu tiên. File `appsettings.json` để trống chuỗi kết nối; không commit mật khẩu vào source.

Chạy bằng Visual Studio: chọn API làm Startup Project, profile API. Chạy GUI cho WinForms; có thể chạy hai project đồng thời. Giao diện HTML và API dùng cùng địa chỉ nên chưa cần cấu hình CORS.

| Đường dẫn | Kết quả |
|---|---|
| `GET /` | Razor Page danh bạ nhân viên |
| `GET /payroll.html` | Giao diện bảng lương hiện có |
| `GET /health` | HTTP 200, trạng thái tiến trình; không kiểm tra SQL Server |
| `GET /api/employees` | HTTP 200 và danh bạ chỉ gồm mã, họ tên, phòng ban, chức vụ, ngày vào làm, trạng thái |
| `GET /api/employees` khi thiếu cấu hình | HTTP 503 dạng ProblemDetails |
| `GET /pages/SalaryInformation/Payroll/` | Chuyển về `/payroll.html` để giữ đường dẫn cũ hoạt động |
| `GET /api/payroll` | Danh sách bảng lương |
| `GET /api/payroll/monthly-attendance` | Chấm công tháng để lập bảng lương |
| `POST /api/payroll/preview` | Tính thử; không ghi database |
| `POST /api/payroll` | Tính và tạo bảng lương |
| `PUT /api/payroll/{id}` | Tính lại và cập nhật bảng lương |
| `DELETE /api/payroll/{id}` | Xóa bảng lương |

Danh bạ co giãn theo màn hình máy tính và điện thoại, có bộ lọc phòng ban/trạng thái, thông báo khi thiếu kết nối SQL Server và trạng thái không có kết quả. Bảng lương dùng bố cục của `PayrollForm` trên WinForms: thanh **Tải lại / Thêm mới / Lưu / Xóa / Tìm nâng cao / Tính lương**, vùng nhập hai cột phía trên và bảng dữ liệu phía dưới. Các trường, cột và thứ tự hiển thị theo form app.

Tìm nhanh theo mã nhân viên, họ tên, kỳ lương hoặc trạng thái. Tìm nâng cao hỗ trợ điều kiện lương thực nhận, các toán tử so sánh và AND/OR/NOT như app. Các khoản tính tự động chỉ hiển thị để xem; BUS tính lại từ dữ liệu chấm công tháng, hợp đồng, phụ cấp và thưởng khi lưu.

Request tạo, cập nhật và tính thử có cùng dạng:

```json
{
  "monthlyAttendanceId": 1,
  "positionAllowance": 500000,
  "penalty": 0,
  "status": "Chờ chi trả"
}
```

Cần chạy script `05_SalaryInformation.sql` sau các script phụ thuộc và có chấm công tháng cùng hợp đồng phù hợp kỳ lương. Có thể tổng hợp công tháng bằng WinForms; mỗi kỳ của một nhân viên chỉ có một bảng lương. Web dùng cùng database và `MyConnection` qua BUS → DAO như WinForms. Hệ thống hiện chưa có đăng nhập/phân quyền; chỉ chạy giao diện bảng lương trong mạng tin cậy cho tới khi thêm xác thực phù hợp.

Lỗi ngoài dự kiến được ghi log phía server và trả ProblemDetails tổng quát. Chưa có xác thực/phân quyền hoặc Swagger/OpenAPI UI.
