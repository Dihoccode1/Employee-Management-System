# Ứng dụng quản lý nhân sự

Ứng dụng C# WinForms + SQL Server theo kiến trúc 3 lớp **GUI → BUS → DAO**. DTO là thư viện truyền dữ liệu dùng chung. WinForms có chức năng tải nhân viên và quản lý dự án, công việc, phân công. Màn hình **Chấm công** hỗ trợ quản lý trạng thái và bản ghi chấm công theo bố cục main–sub.

## Cấu trúc

```text
HumanResourceManagement.sln
Directory.Build.props
src/
  API/                             # ASP.NET Core Razor Pages + Web API
    Controllers/                   # HumanResources, ProjectManagement, SalaryInformation
    Configuration/                 # Cấu hình kết nối database
    Extensions/                    # Đăng ký service BUS qua DI
    Pages/                         # Danh bạ nhân viên Razor
    Properties/launchSettings.json
    wwwroot/                       # CSS/JavaScript và trang bảng lương cũ
      payroll.html                   # Giao diện bảng lương hiện có
      css/
      js/services/                 # Gọi HTTP API
      pages/                       # Ba nhóm nghiệp vụ, thư mục cho từng module
    Program.cs
    appsettings.json
    API.http                       # Request mẫu
  GUI/
    Forms/
      MainForm.cs                  # Kèm MainForm.Designer.cs
      HumanResources/              # Xanh lá: nhân sự
      ProjectManagement/           # Đỏ: dự án và công việc
      SalaryInformation/          # Xanh lam: chấm công, lương thưởng
      Lookups/
      Statistics/
      Settings/
    Selection/
    Reports/
    Controls/
    Resources/
  BUS/
    HumanResources/
    ProjectManagement/
    SalaryInformation/
    ServiceFactory.cs
    Statistics/
    Settings/
    ImportExport/
    Reporting/
  DAO/
    HumanResources/
    ProjectManagement/
    SalaryInformation/
    Infrastructure/MyConnection.cs
    Statistics/
    Settings/
  DTO/
    HumanResources/
    ProjectManagement/
    SalaryInformation/
    Statistics/
    Settings/
database/
  01_CreateDatabase.sql
  02_SeedData.sql
  03_ProjectManagement.sql
  04_ProjectManagementSeed.sql
  05_SalaryInformation.sql
  06_DemoSeed.sql
docs/
  diagrams/                        # Ảnh ERD và file draw.io gốc
  architecture.md
  project-requirements.md
  web-api.md                       # Cấu trúc và cách phát triển phần web
  report/
  screenshots/
```

Ba nhóm màu có cùng cách chia module trong `GUI/Forms`, `BUS`, `DAO`, `DTO`, `API/Controllers` và `API/wwwroot/pages`:

| Màu trên ERD | Thư mục nhóm | Các module con |
|---|---|---|
| Xanh lá | `HumanResources` | `Departments`, `Positions`, `Employees`, `Contracts` |
| Đỏ | `ProjectManagement` | `Projects`, `ProjectDetails`, `Tasks`, `Assignments` |
| Xanh lam | `SalaryInformation` | `MonthlyAttendance`, `Attendance`, `AttendanceStatuses`, `Payroll`, `SeniorityAllowanceRules`, `EmployeeSeniorityAllowances`, `EmployeeRewards`, `RewardRules` |

Các phần hỗ trợ như `Lookups`, `Statistics`, `Settings`, nhập/xuất file và kết nối database được dùng chung. Thư mục chưa triển khai có `.gitkeep` để giữ trong Git. ProjectManagement đã có code và script SQL riêng; các nhóm còn lại giữ phạm vi hiện có.

## Sơ đồ cơ sở dữ liệu (ERD)

[![Sơ đồ ERD quản lý nhân sự](docs/diagrams/ERD_quan_ly_nhan_su.png)](docs/diagrams/ERD_quan_ly_nhan_su.png)

Nhấn vào hình để xem ảnh lớn.

[ERD quản lý nhân sự — file draw.io](docs/diagrams/ERD_QLNS.drawio)

Tải file và mở bằng draw.io/diagrams.net để xem hoặc chỉnh sửa. Sơ đồ gốc được giữ làm tài liệu tham khảo. ProjectManagement triển khai theo các điều chỉnh đã thống nhất: quan hệ một–nhiều từ Dự án đến Phân công, bỏ khóa ngoại ngược và bỏ điểm đánh giá đóng góp. Xem [hướng dẫn ProjectManagement](docs/project-management.md).

## Chạy ứng dụng

1. Cài .NET 10 SDK, SQL Server và IDE hỗ trợ .NET 10/WinForms.
2. Dùng SQL Server Management Studio chạy `database/01_CreateDatabase.sql`, rồi `database/02_SeedData.sql` trên database mới. Nếu đã có database thì bỏ qua hai script này. Tiếp tục chạy `database/03_ProjectManagement.sql` để tạo bốn bảng dự án, rồi chạy `database/05_SalaryInformation.sql` để tạo tám bảng chấm công, lương, phụ cấp và khen thưởng. Có thể chạy `database/04_ProjectManagementSeed.sql` nếu muốn dữ liệu dự án mẫu. Nếu `Attendance` hoặc `Payroll` bản khung cũ đã có dữ liệu, script 05 dừng và giữ dữ liệu để xử lý chuyển đổi riêng.
3. Mở PowerShell tại thư mục solution:

```powershell
$env:HRM_CONNECTION_STRING = 'Server=localhost;Database=HumanResourceManagement;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet restore HumanResourceManagement.sln
dotnet build HumanResourceManagement.sln --no-restore
dotnet run --project src/GUI
```

Thay localhost bằng tên SQL Server thực tế, ví dụ .\SQLEXPRESS. TrustServerCertificate=True chỉ dành cho phát triển cục bộ; khi triển khai dùng chứng chỉ hợp lệ. Không lưu mật khẩu vào Git.

Hoặc mở solution trong Visual Studio, đặt GUI làm Startup Project. Cần thiết lập biến môi trường trước khi mở IDE. Bấm **Tải danh sách nhân viên** để kiểm tra kết nối. Bốn nút **Dự án / Chi tiết dự án / Công việc / Phân công** mở các màn hình quản lý tương ứng.

Để thêm dữ liệu, đi theo thứ tự Dự án → Chi tiết dự án → Công việc → Phân công. Chọn một dòng để sửa, bấm **Thêm mới** để nhập bản ghi mới, rồi **Lưu**. Chỉ xóa được khi không còn dữ liệu con. Trạng thái nhập bằng chữ; tiến độ, thưởng và phụ cấp đều nhập tay. Với ngày hoàn thành chưa có, bỏ dấu chọn ở ô ngày.

Kiểm thử BUS, không cần SQL Server:

```powershell
dotnet run --project tests/ProjectManagement.Tests
```

Hướng dẫn đọc code và kiểm thử SQL nằm trong [docs/project-management.md](docs/project-management.md).

## Thông tin lương

Chạy lại `05_SalaryInformation.sql` để cập nhật bảng lương cho nhân viên không có phụ cấp, rồi mở **Thông tin lương** trên WinForms.

1. Trong **Chấm công ngày**, tạo và chọn trạng thái ở danh sách trên. Bấm **…** để chọn nhân viên và lưu ngày làm ở danh sách dưới.
2. Trong **Chấm công tháng**, chọn nhân viên, tháng, năm và nhập ngày công chuẩn. Bấm **Tổng hợp công** để xem kết quả, rồi **Lưu**.
3. Tạo quy định phụ cấp/thưởng và các khoản của nhân viên nếu phát sinh.
4. Trong **Bảng lương**, chọn bản tổng hợp công của nhân viên có hợp đồng hiệu lực. Nhập phụ cấp chức vụ và tiền phạt, rồi bấm **Tính lương** để xem trước hoặc **Lưu**.

Quy tắc demo trong BUS:

- `Có mặt` hoặc `Đi làm` tính một ngày làm. Giờ vượt 8 giờ/ngày được ghi nhận là tăng ca, có hỗ trợ ca qua nửa đêm. `Nghỉ hưởng lương` tính thêm vào công hưởng lương. `Nghỉ có phép` được tính là nghỉ không lương nếu dùng đúng tên trạng thái này. `Nghỉ không phép` thuộc nhóm nghỉ không lương. Trạng thái khác cần được bổ sung quy tắc trước khi tổng hợp.
- Lương thực nhận = lương hợp đồng × công tính lương / công chuẩn + thưởng + phụ cấp − phạt. BUS lấy hợp đồng có ngày bắt đầu mới nhất giao với kỳ, cộng thưởng ghi trong kỳ và phụ cấp còn hiệu lực. Khoản có dự án được xếp vào nhóm dự án. Giờ tăng ca hiện dùng để xem tổng công, chưa quy đổi thành tiền.
- Mã bản ghi do SQL Server sinh. Công tháng và tiền thực nhận là trường chỉ đọc trên form. Tìm nâng cao trên sáu màn hình mới kết hợp từ khóa với một điều kiện số bằng `AND`, `OR`, `NOT`.

Để có dữ liệu thử, chạy `database/06_DemoSeed.sql` sau script `03`. Script bổ sung đến tổng 55 nhân viên và 12 dự án, giữ các bản ghi đã có.

## Chạy web nhân viên và API

Sau khi tạo database và đặt `HRM_CONNECTION_STRING` như trên:

```powershell
dotnet run --project src/API
```

Mở `http://localhost:5080` để dùng **Danh bạ nhân viên**. Trang Razor đọc dữ liệu nhân viên thật từ SQL Server qua `EmployeeService` và hỗ trợ tìm theo mã, họ tên, phòng ban, chức vụ; lọc theo phòng ban và trạng thái. Trang chỉ hiển thị dữ liệu danh bạ, không hiển thị lương, ngày sinh, số điện thoại hoặc email cá nhân. Bảng lương hiện có vẫn mở tại `http://localhost:5080/payroll.html`. `GET /health` kiểm tra API đang chạy, không kiểm tra database. Có thể dùng file `src/API/API.http` để gửi request.

Nếu chưa cấu hình database hoặc SQL Server chưa kết nối được, trang danh bạ hiển thị hướng dẫn cấu hình/thử lại. Xem [hướng dẫn web/API](docs/web-api.md) để biết luồng Razor, API và trang bảng lương.

## Quy ước

- GUI gọi BUS, không viết SQL trong Form.
- Trang Razor và JavaScript gọi BUS/API theo luồng phù hợp: Razor danh bạ gọi `EmployeeService`; bảng lương JavaScript gọi controller qua HTTP. API và GUI là hai phần giao diện của cùng hệ thống, không tham chiếu nhau.
- BUS kiểm tra dữ liệu và áp dụng quy tắc nghiệp vụ.
- DAO truy cập SQL Server; dùng tham số SQL khi thêm dữ liệu đầu vào.
- DTO chỉ chứa dữ liệu, không phụ thuộc UI hay database.
- Thêm chức năng theo thứ tự DTO → DAO → BUS → GUI.
- Theo yêu cầu môn học, tìm kiếm trên `ArrayList` sẽ nằm trong BUS; biến `static` phục vụ chọn dữ liệu giữa các Form sẽ nằm trong GUI.
- Xem [kiến trúc](docs/architecture.md) và [đối chiếu yêu cầu đồ án](docs/project-requirements.md) trước khi triển khai.
