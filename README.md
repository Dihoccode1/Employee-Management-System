# Ứng dụng quản lý nhân sự

Ứng dụng C# WinForms + SQL Server theo kiến trúc 3 lớp **GUI → BUS → DAO**. Model được đặt trực tiếp trong DAO và truyền dữ liệu giữa các lớp. WinForms có chức năng tải nhân viên và quản lý dự án, công việc, phân công. Màn hình **Chấm công** hỗ trợ quản lý trạng thái và bản ghi chấm công theo bố cục main–sub.

## Cấu trúc

Mỗi thực thể có bộ **GUI (`Form.cs`) → BUS (`Service.cs`) → DAO (`Dao.cs`)** và model dữ liệu trong DAO, kết nối SQL Server bằng **MyConnection**. Xem [bảng file theo từng thực thể](docs/architecture.md#file-theo-từng-thực-thể). Form chấm công giữ hai danh sách main–sub; thêm/sửa/xóa trạng thái nằm trong form Trạng thái chấm công riêng.

```text
HumanResourceManagement.sln
Directory.Build.props
GUI/
  GUI.csproj
  Program.cs
  MainForm.cs
  MainForm.Designer.cs
  EmployeeForm.cs
  PayrollForm.cs
  EmployeeLookupForm.cs
  ...                              # Các form và file hỗ trợ khác
BUS/
  BUS.csproj
  EmployeeService.cs
  BangLuongBUS.cs
  ServiceFactory.cs
  SalaryValidation.cs
  EmployeeExcelService.cs
  ...
DAO/
  DAO.csproj
  Employee.cs                      # Model: dữ liệu của nhân viên
  EmployeeDao.cs                   # Truy vấn nhân viên
  Payroll.cs
  BangLuongDAO.cs
  MyConnection.cs
  SqlParameterHelper.cs
  ...                              # Model, DAO, interface và helper
Web/
  Web.csproj
  Program.cs
  Web.http
  Controllers/
    EmployeesController.cs
    PayrollController.cs
  Configuration/
  Extensions/
  Models/
  Properties/
  Pages/
    Payroll.cshtml                 # Giao diện bảng lương bằng Razor
    Payroll.cshtml.cs              # Handler GET/POST bằng C#
    Shared/
  wwwroot/
    css/
    js/
database/                          # Script SQL Server
docs/                              # ERD, kiến trúc, hướng dẫn
tests/ProjectManagement.Tests/
```

GUI, BUS và DAO đặt file trực tiếp trong từng project theo cách tổ chức của Pharma-Pos. Mỗi thực thể có ba file xử lý chính và một model, ví dụ `EmployeeForm.cs` → `EmployeeService.cs` → `EmployeeDao.cs`, kèm `DAO/Employee.cs`. Các file hỗ trợ cũng đặt trực tiếp trong lớp sử dụng chúng. Danh sách đầy đủ nằm trong [kiến trúc](docs/architecture.md).

`bin/` và `obj/` do .NET tạo khi build, được Git bỏ qua và ẩn trong Explorer của VS Code.

## Sơ đồ cơ sở dữ liệu (ERD)

[![Sơ đồ ERD quản lý nhân sự](docs/diagrams/ERD_quan_ly_nhan_su.png)](docs/diagrams/ERD_quan_ly_nhan_su.png)

Nhấn vào hình để xem ảnh lớn.

[ERD quản lý nhân sự — file draw.io](docs/diagrams/ERD_QLNS.drawio)

Tải file và mở bằng draw.io/diagrams.net để xem hoặc chỉnh sửa. Sơ đồ gốc được giữ làm tài liệu tham khảo. ProjectManagement triển khai theo các điều chỉnh đã thống nhất: quan hệ một–nhiều từ Dự án đến Phân công, bỏ khóa ngoại ngược và bỏ điểm đánh giá đóng góp. Xem [hướng dẫn ProjectManagement](docs/project-management.md).

## Chạy ứng dụng

1. Cài .NET 10 SDK, SQL Server và IDE hỗ trợ .NET 10/WinForms.
2. Database hiện tại dùng khóa chuỗi như `Employee_ID = NV001`, `Department_ID = PB001`, `Payroll_ID = BL001`. Nếu đã có cấu trúc này thì dùng trực tiếp, không chạy lại các script schema cũ. Với database mới, chạy lần lượt `01_CreateDatabase.sql`, `02_SeedData.sql`, `03_ProjectManagement.sql`, `05_SalaryInformation.sql`, `07_HumanResourcesAndSettingsUpgrade.sql`, rồi `09_SingleBusinessKeys.sql` trong thư mục `database/`. Dữ liệu mẫu từ script 04 hoặc 06 cần nạp trước script 09.
3. Mở PowerShell tại thư mục solution:

```powershell
$env:HRM_CONNECTION_STRING = 'Server=localhost;Database=HumanResourceManagement;Integrated Security=True;Encrypt=True;TrustServerCertificate=True'
dotnet restore HumanResourceManagement.sln
dotnet build HumanResourceManagement.sln --no-restore
dotnet run --project GUI
```

Thay localhost bằng tên SQL Server thực tế, ví dụ .\SQLEXPRESS. TrustServerCertificate=True chỉ dành cho phát triển cục bộ; khi triển khai dùng chứng chỉ hợp lệ. Không lưu mật khẩu vào Git.

Hoặc mở solution trong Visual Studio, đặt GUI làm Startup Project. Cần thiết lập biến môi trường trước khi mở IDE. Mở **Hồ sơ nhân viên** để tải dữ liệu nhân viên và kiểm tra kết nối. Bốn nút **Dự án / Chi tiết dự án / Công việc / Phân công** mở các màn hình quản lý tương ứng.

**Hồ sơ nhân viên** gộp danh sách và quản lý hồ sơ trong một màn hình. Bốn nút **Thêm / Sửa / Xóa / Tìm kiếm nâng cao** luôn bấm được để chuyển vùng chức năng bên dưới; nút đang chọn đổi màu xanh lá. Chọn **Thêm**, nhập hồ sơ rồi **Lưu nhân viên mới**. Chọn **Sửa**, chọn nhân viên trong bảng rồi **Lưu thay đổi**. Chọn **Xóa**, kiểm tra thông tin chỉ đọc của nhân viên rồi **Xác nhận xóa**. Trong **Tìm kiếm nâng cao**, nhập họ tên/mã, chọn phòng ban/chức vụ/trạng thái, nhập khoảng lương hoặc đánh dấu ngày vào làm cần lọc rồi bấm **Tìm kiếm**. Ô trống được bỏ qua; có thể chọn khớp tất cả (AND), khớp ít nhất một (OR), hoặc loại trừ kết quả (NOT). **Xóa bộ lọc** đưa danh sách về toàn bộ nhân viên. Việc lọc `ArrayList` nằm trong BUS. Nhập/xuất Excel và tra cứu phòng ban/chức vụ vẫn có tại đây. Chức năng Hợp đồng đã bỏ khỏi menu, hồ sơ và các lớp GUI/BUS/DAO; bảng dữ liệu cũ được giữ trong SQL. Menu không còn mục Danh sách nhân viên riêng.

Để thêm dữ liệu, đi theo thứ tự Dự án → Chi tiết dự án → Công việc → Phân công. **Quản lý dự án** có bốn chế độ **Thêm / Sửa / Xóa / Tìm kiếm nâng cao**; nút đang chọn tô xanh lá. Thêm tự hiện mã `DA...` chỉ đọc, rồi bấm **Lưu dự án mới**. Sửa/Xóa cần chọn dòng và dùng **Lưu thay đổi** hoặc **Xác nhận xóa**. Bộ lọc có mã, tên, phòng ban, người quản lý, trạng thái, mô tả, khoảng ngân sách và ngày bắt đầu; hỗ trợ khớp tất cả/ít nhất một/loại trừ trong BUS. **Công việc** và **Phân công** có bốn chế độ Thêm/Sửa/Xóa/Tìm kiếm nâng cao, nút đang chọn màu xanh lá. Tìm nâng cao dùng các ô có nhãn và ghép AND/OR/NOT trong BUS: Công việc có mã/tên, chi tiết dự án, loại, ưu tiên, trạng thái, khoảng tiến độ và ngày bắt đầu; Phân công có mã, công việc, nhân viên, trạng thái, khoảng tiến độ/điểm đóng góp và ngày phân công. Chọn Thêm rồi Lưu công việc mới/Lưu phân công mới; Sửa/Xóa cần chọn dòng và dùng Lưu thay đổi/Xác nhận xóa. Mã CVIEC.../PC... tự hiện và chỉ đọc. Chỉ xóa được khi không còn dữ liệu con. Trạng thái nhập bằng chữ; tiến độ, thưởng và phụ cấp đều nhập tay. Với ngày hoàn thành chưa có, bỏ dấu chọn ở ô ngày.

**Chi tiết dự án** giữ hai bảng Main–Sub: chọn dự án ở bảng trên, xem chi tiết của dự án đó ở bảng dưới. Bốn nút **Thêm / Sửa / Xóa / Tìm kiếm nâng cao** chuyển chế độ, nút đang chọn tô xanh lá. Thêm hiển thị mã `CTDA...` chỉ đọc và dùng **Lưu chi tiết mới**. Sửa/Xóa cần chọn dòng chi tiết rồi **Lưu thay đổi** hoặc **Xác nhận xóa**. Tìm nâng cao lọc theo mã/trạng thái và khoảng tiến độ/phụ cấp/thưởng, luôn giới hạn trong dự án đang chọn kể cả OR/NOT; Xóa bộ lọc trả về toàn bộ chi tiết của dự án đó. Phụ cấp, thưởng và tiến độ vẫn nhập tay; mã chính thức do SQL Server sinh qua DAO dùng `MyConnection`.

Kiểm thử BUS, không cần SQL Server:

```powershell
dotnet run --project tests/ProjectManagement.Tests
```

Hướng dẫn đọc code và kiểm thử SQL nằm trong [docs/project-management.md](docs/project-management.md).

Kiểm tra mở rộng trước demo (tự tạo và dọn database kiểm thử riêng, không ghi vào dữ liệu demo):

```powershell
$env:HRM_TEST_SQL_SERVER = '.\SQL0405'
dotnet run --project tests/ProjectManagement.Tests -- --demo-audit
```

Đối chiếu chỉ đọc các service với database đang cấu hình trong `HRM_CONNECTION_STRING`, tính thử công/lương và xuất kiểm tra Excel/PDF:

```powershell
dotnet run --project tests/ProjectManagement.Tests -- --live-read
```

Các tệp kiểm tra được lưu trong `tests/ProjectManagement.Tests/bin/Debug/net10.0/DemoAuditFiles` và không đưa lên Git. Nhập nhân viên từ Excel kiểm tra toàn bộ lô ở BUS rồi dùng một transaction trong DAO; lỗi kiểm tra hoặc SQL không để lại các dòng đã nhập dở dang. Tổng hợp chấm công tháng đọc `STANDARD_WORK_HOURS` từ tham số SQL Server. Khi sửa dữ liệu nguồn, thực hiện tổng hợp công tháng và lưu, sau đó tính lại bảng lương và lưu để cập nhật kết quả đã ghi trước đó.

Ô **Họ và tên** khớp nguyên từ hoặc cụm từ liên tiếp, không phân biệt hoa/thường: tìm `An` không trả về `Anh`, `Khang`, `Trang` hay phần họ `Thanh`. Có thể nhập `Văn An` để tìm cả cụm; tìm kiếm giữ phân biệt dấu tiếng Việt.

Khi chọn **Thêm**, ô **Mã NV** tự hiện mã kế tiếp như `NV056` và chỉ cho xem. Mở lại chế độ Thêm hoặc bấm Làm mới không tiêu thụ mã; SQL Server sinh mã chính thức khi lưu để các lần thêm đồng thời không trùng nhau. Sau khi lưu, app thông báo mã đã tạo và cập nhật mã kế tiếp.

**Phòng ban** dùng cùng cách thao tác: bốn nút Thêm/Sửa/Xóa/Tìm kiếm nâng cao chuyển vùng bên dưới và tô xanh lá chế độ đang chọn. Chế độ Thêm tự hiện mã `PB...` chỉ đọc, rồi bấm **Lưu phòng ban mới**. Sửa/Xóa yêu cầu chọn dòng và dùng **Lưu thay đổi** hoặc **Xác nhận xóa**. Bộ lọc có ô mã, tên, mô tả cùng tùy chọn khớp tất cả/ít nhất một/loại trừ. SQL Server vẫn sinh mã chính thức qua DAO dùng `MyConnection`; xem mã không làm tăng số.

**Chức vụ** cũng có bốn chế độ và mã `CV...` tự hiện, chỉ đọc. Form giữ tên, mô tả và phụ cấp chức vụ (đồng, tối đa hai chữ số thập phân). Tìm nâng cao lọc theo mã/tên/mô tả và khoảng phụ cấp; hai cận phụ cấp được xét cùng nhau khi kết hợp các tiêu chí. Sửa giữ nguyên mã, Xóa có bước xác nhận và tuân thủ ràng buộc tham chiếu trong database.

## Thông tin lương

Bấm **Thông tin lương** ở thanh bên sẽ mở thẳng **Bảng lương** trong vùng làm việc. Tám mục chuyển bằng tab phía trên, không qua màn hình chọn ô hoặc mở cửa sổ quản lý riêng. Các tab tải dữ liệu khi mở lần đầu và giữ nội dung đang nhập khi chuyển qua lại.

Tám màn hình Chấm công ngày, Chấm công tháng, Bảng lương, Quy định phụ cấp, Phụ cấp nhân viên, Quy định thưởng, Khen thưởng nhân viên và Trạng thái chấm công đều có **Thêm / Sửa / Xóa / Tìm kiếm nâng cao**. Nút đang chọn màu xanh lá; các nút lưu/xác nhận nằm riêng bên dưới. Sửa/Xóa cần chọn dòng, Xóa chuyển thông tin sang chỉ đọc và có bước xác nhận. Mã `CC`, `CCT`, `BL`, `QDPC`, `PCNV`, `QDT`, `KT`, `TTCC` tự hiện và không cho nhập; SQL Server sinh mã chính thức khi lưu qua DAO dùng `MyConnection`.

**Tính lương** và **Tổng hợp công** dùng ở chế độ Thêm/Sửa; các ô kết quả luôn chỉ đọc. Tìm nâng cao nằm ngay trong form, hỗ trợ AND/OR/NOT và các phép so sánh số `=`, `<>`, `>`, `>=`, `<`, `<=`. Chấm công ngày giữ hai bảng trạng thái–chấm công; bộ lọc nhân viên/mã/khoảng ngày luôn nằm trong trạng thái đang chọn. Tất cả bộ lọc xử lý `ArrayList` tại BUS.

Sau khi database đã dùng khóa chuỗi theo script 09, mở **Thông tin lương** trên WinForms. Các mã chấm công, phụ cấp, thưởng và bảng lương được SQL Server tự sinh khi lưu.

1. Trong **Chấm công ngày**, tạo và chọn trạng thái ở danh sách trên. Bấm **…** để chọn nhân viên và lưu ngày làm ở danh sách dưới.
2. Trong **Chấm công tháng**, chọn nhân viên, tháng, năm và nhập ngày công chuẩn. Bấm **Tổng hợp công** để xem kết quả, rồi **Lưu**.
3. Tạo quy định phụ cấp/thưởng và các khoản của nhân viên nếu phát sinh.
4. Trong **Bảng lương**, chọn bản tổng hợp công của nhân viên. Lương cơ bản lấy từ Hồ sơ nhân viên. Nhập phụ cấp chức vụ và tiền phạt, rồi bấm **Tính lương** để xem trước hoặc **Lưu**.

Quy tắc demo trong BUS:

- `Có mặt` hoặc `Đi làm` tính một ngày làm. Giờ vượt 8 giờ/ngày được ghi nhận là tăng ca, có hỗ trợ ca qua nửa đêm. `Nghỉ hưởng lương` tính thêm vào công hưởng lương. `Nghỉ có phép` được tính là nghỉ không lương nếu dùng đúng tên trạng thái này. `Nghỉ không phép` thuộc nhóm nghỉ không lương. Trạng thái khác cần được bổ sung quy tắc trước khi tổng hợp.
- Lương thực nhận = lương cơ bản hiện hành × công tính lương / công chuẩn + thưởng + phụ cấp − phạt. BUS lấy CurrentBaseSalary từ hồ sơ nhân viên, cộng thưởng ghi trong kỳ và phụ cấp còn hiệu lực. Bảng lương đã lưu giữ nguyên số tiền; tính lại kỳ cũ sẽ dùng mức lương hiện hành trong hồ sơ. Khoản có dự án được xếp vào nhóm dự án. Giờ tăng ca hiện dùng để xem tổng công, chưa quy đổi thành tiền.
- Mã bản ghi do SQL Server sinh. Công tháng và tiền thực nhận là trường chỉ đọc trên form. Tìm nâng cao trên sáu màn hình mới kết hợp từ khóa với một điều kiện số bằng `AND`, `OR`, `NOT`.

Với database mới, có thể nạp `database/06_DemoSeed.sql` sau script `03` và trước script `09`. Database local đã có dữ liệu thì dùng trực tiếp các bản ghi hiện tại.

Để mở rộng bộ dữ liệu đã chuyển sang khóa chuỗi, sao lưu database rồi chạy [database/10_ExpandedDemoSeed.sql](database/10_ExpandedDemoSeed.sql). Script bổ sung lên **165 nhân viên, 165 hợp đồng, 20 phòng ban, 8 chức vụ và 40 dự án**; mỗi dự án có 3 chi tiết, mỗi chi tiết có 2 công việc, mỗi công việc có 3 người được phân công. Dữ liệu là giả lập, email dùng miền `.example`. Script giữ bản ghi hiện có, bổ sung các ngày còn thiếu theo lịch thứ Hai–thứ Bảy trong **09–11/2026**, tổng hợp lại công tháng và tính lại bảng lương theo công thức BUS hiện tại (lương cơ bản từ hồ sơ nhân viên, tăng ca chỉ thống kê giờ). Phụ cấp chức vụ, tiền phạt và trạng thái đã nhập trong bảng lương cũ được giữ; số tiền thực nhận được cập nhật theo dữ liệu công, thưởng và phụ cấp mới. Chạy lại không sinh trùng. Các danh mục quy định và tham số hệ thống giữ nguyên.

Để nâng tiếp từ bộ 165 nhân viên lên **500 nhân viên, 500 hợp đồng, 55 phòng ban và 90 dự án**, sao lưu database rồi chạy [database/11_Expanded500DemoSeed.sql](database/11_Expanded500DemoSeed.sql) sau script 10. Bộ mới giữ 8 chức vụ, có 270 chi tiết dự án, 540 công việc, 4 người/công việc (2.160 phân công). Cả 55 phòng đều có nhân viên và ít nhất một dự án. Công ngày, công tháng, phụ cấp, thưởng và bảng lương kỳ 09–11/2026 được bổ sung, tính lại theo cùng quy tắc trên. Script chạy lại không sinh trùng; sau khi mở rộng lên 500 người, không chạy lại script 10 vì mục tiêu của script 10 là bộ 165 người.

## Màn hình thống kê tổng hợp

Trong app, mở **Thống kê tổng hợp** để xem bộ lọc, số tổng, bảng, biểu đồ cột và biểu đồ tròn. Chọn loại thống kê, kỳ và khoảng ngày rồi bấm **Cập nhật bảng**; khi đổi loại thống kê, app tự nạp loại vừa chọn. Bảng, biểu đồ và Excel/PDF dùng cùng dữ liệu đã tải.

| Loại thống kê | Chỉ tiêu | Cách lọc |
| --- | --- | --- |
| Dự án | Ngân sách, phụ cấp, thưởng | Ngày bắt đầu dự án; phụ cấp/thưởng từ chi tiết dự án |
| Bảng lương theo kỳ | Thực nhận, đã chi trả, chưa chi trả | Kỳ lương tháng; trạng thái khác `Đã chi trả` xếp vào chưa chi trả |
| Bảng lương theo phòng ban | Thực nhận, tổng thưởng, tổng phụ cấp | Kỳ lương tháng; nhóm theo phòng ban hiện tại của nhân viên |
| Nhân viên tuyển mới theo phòng ban | Tuyển mới, còn hoạt động, ngừng hoạt động | Ngày vào làm; cờ hoạt động và phòng ban hiện tại |
| Chấm công tháng | Đi làm, nghỉ hưởng lương, nghỉ không lương | Tháng chấm công; giữ số ngày lẻ, không cộng trùng loại nghỉ |

Lương và chấm công tính **trọn các tháng giao khoảng lọc**, hỗ trợ tháng/quý/năm. Các báo cáo theo phòng ban dùng khoảng ngày để lọc rồi nhóm theo phòng ban. Tổng năm độc lập với khoảng lọc. **Chi tiết** của dự án giữ ba bảng ngân sách/phụ cấp/thưởng hiện có. **Xuất Excel** lưu `.xls`; **Xuất PDF** mở xem trước và lưu báo cáo tương ứng. Dữ liệu đi qua GUI → BUS → DAO và `MyConnection`, không thay đổi cấu trúc database.

## Chạy web và API

Sau khi tạo database và đặt `HRM_CONNECTION_STRING` như trên:

```powershell
dotnet run --project Web
```

Mở `http://localhost:5080` để vào thẳng bảng lương nhân viên. Web dùng **ASP.NET Core Razor Pages**: `Pages/Payroll.cshtml` dựng giao diện và `Pages/Payroll.cshtml.cs` xử lý GET/POST bằng C#, theo cách tổ chức của mẫu Web_CSharp. Trang giữ bố cục bảng lương WinForms, dùng chung BUS → DAO → MyConnection. Các API vẫn có thể gọi riêng bằng `Web/Web.http`; `GET /health` kiểm tra tiến trình, không kiểm tra database.

Web vẫn mở được khi chưa cấu hình database và hiển thị thông báo ngay trên trang; API bảng lương trả HTTP 503. Xem [hướng dẫn web/API](docs/web-api.md) để cấu hình và sử dụng trang bảng lương.

## Quy ước

- GUI gọi BUS, không viết SQL trong Form.
- Razor PageModel nhận GET/POST rồi gọi BUS; JavaScript hỗ trợ chọn dòng và tự gửi tìm nhanh. API Controller cũng gọi BUS. Web và GUI không tham chiếu nhau.
- BUS kiểm tra dữ liệu và áp dụng quy tắc nghiệp vụ.
- DAO truy cập SQL Server; dùng tham số SQL khi thêm dữ liệu đầu vào.
- Model trong DAO chứa dữ liệu truyền giữa các lớp; truy vấn SQL nằm trong các file Dao.cs.
- Thêm chức năng theo thứ tự model → DAO → BUS → GUI.
- Theo yêu cầu môn học, tìm kiếm trên `ArrayList` sẽ nằm trong BUS; biến `static` phục vụ chọn dữ liệu giữa các Form sẽ nằm trong GUI.
- Xem [kiến trúc](docs/architecture.md) và [đối chiếu yêu cầu đồ án](docs/project-requirements.md) trước khi triển khai.
