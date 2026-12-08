# Ứng dụng quản lý nhân sự

Ứng dụng C# WinForms + SQL Server theo kiến trúc 3 lớp **GUI → BUS → DAO**. Model được đặt trực tiếp trong DAO và truyền dữ liệu giữa các lớp. WinForms có chức năng tải nhân viên và quản lý dự án, công việc, phân công. Màn hình **Chấm công** hỗ trợ quản lý trạng thái và bản ghi chấm công theo bố cục main–sub.

## Cấu trúc

Tên file, thư mục, lớp, hàm, biến và thuộc tính do dự án tự định nghĩa nhìn chung dùng tiếng Anh. Riêng 6 file BUS/DAO của Bảng lương, Phụ cấp nhân viên và Khen thưởng nhân viên dùng tiếng Việt không dấu: `BangLuongBUS/DAO`, `PhuCapNhanVienBUS/DAO`, `KhenThuongNhanVienBUS/DAO`; các hàm như `Them`, `Sua`, `Xoa`, `TimKiem`, `DocDanhSach`, `TinhLuongAsync` và biến như `bang_luong`, `ket_noi`, `danh_sach` cũng dùng tiếng Việt không dấu. Lớp/hàm/thuộc tính dùng PascalCase; biến và trường dữ liệu nội bộ dùng snake_case. Comment và nội dung giao diện giữ tiếng Việt. Tên bảng SQL dùng tiếng Việt không dấu như `NhanVien`, `PhongBan`, `BangLuong`; tên cột SQL, model dùng chung, lớp `MyConnection`, mã dữ liệu và khóa JSON của API giữ nguyên. Mở solution `HumanResourceManagement.sln`; dữ liệu thật vẫn dùng database `HumanResourceManagement`.

Mỗi thực thể có bộ **GUI (`...Form.cs`) → BUS (`...BUS.cs`) → DAO (`...DAO.cs`)** và model dữ liệu trong DAO, kết nối SQL Server bằng **MyConnection**. Xem [bảng file theo từng thực thể](docs/architecture.md#file-theo-từng-thực-thể). Form chấm công giữ hai danh sách main–sub; thêm/sửa/xóa trạng thái nằm trong form Trạng thái chấm công riêng.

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
  EmployeeBUS.cs
  BangLuongBUS.cs
  PhuCapNhanVienBUS.cs
  KhenThuongNhanVienBUS.cs
  ServiceFactory.cs
  SalaryValidation.cs
  EmployeeExcelBUS.cs
  ...
DAO/
  DAO.csproj
  Employee.cs                      # Model: dữ liệu của nhân viên
  EmployeeDAO.cs                   # Truy vấn nhân viên
  Payroll.cs
  BangLuongDAO.cs
  PhuCapNhanVienDAO.cs
  KhenThuongNhanVienDAO.cs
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
database/                     # Script SQL Server
docs/                          # ERD, kiến trúc, hướng dẫn
tests/HumanResourceManagement.Tests/
```

GUI, BUS và DAO đặt file trực tiếp trong từng project theo cách tổ chức của Pharma-Pos. Mỗi thực thể có ba file xử lý chính và một model, ví dụ `EmployeeForm.cs` → `EmployeeBUS.cs` → `EmployeeDAO.cs`, kèm `DAO/Employee.cs`. Các file hỗ trợ cũng đặt trực tiếp trong lớp sử dụng chúng. Danh sách đầy đủ nằm trong [kiến trúc](docs/architecture.md).

`bin/` và `obj/` do .NET tạo khi build, được Git bỏ qua và ẩn trong Explorer của VS Code.

Bản `BangLuongBUS.cs` tham khảo trước đây được giữ tại `docs/references/BangLuongBUS.cs.txt`, không tham gia biên dịch. `BUS/BangLuongBUS.cs` hiện là lớp nghiệp vụ đang được app và web sử dụng.

## Sơ đồ cơ sở dữ liệu (ERD)

[![Sơ đồ ERD quản lý nhân sự](docs/diagrams/human_resources_erd.png)](docs/diagrams/human_resources_erd.png)

Nhấn vào hình để xem ảnh lớn.

[ERD quản lý nhân sự — file draw.io](docs/diagrams/ERD_HumanResources.drawio)

Tải file và mở bằng draw.io/diagrams.net để xem hoặc chỉnh sửa. Sơ đồ gốc được giữ làm tài liệu tham khảo. Quản lý dự án triển khai theo các điều chỉnh đã thống nhất: quan hệ một–nhiều từ Dự án đến Phân công, bỏ khóa ngoại ngược và bỏ điểm đánh giá đóng góp. Xem [hướng dẫn quản lý dự án](docs/project-management.md).

## Chạy ứng dụng

**Bảng lương công ty theo kỳ**: chọn tháng/năm chỉ đọc bảng lương đã lưu; vùng bảng trống ghi rõ kỳ chưa có lương. Bấm **Tính lương** mới lập bản tính tạm trong bộ nhớ từ công tháng, dự án, phụ cấp và thưởng; thao tác này chưa tạo bảng lương hoặc chứng từ phụ cấp/thưởng trong SQL. Bấm **Lưu** mới ghi đúng số đã tính trong cùng giao dịch; đổi kỳ hoặc tải lại bỏ bản tính tạm. Khi tính, nhân viên đang làm việc và đã vào làm trong kỳ vẫn có dòng dù chưa có công tháng: hiện mã tạm, tên, tháng/năm, trạng thái **Chưa có công tháng**; các ô ngày công và tiền để trống, không điền 0. Lương/công đã có của người nghỉ việc vẫn được giữ; không tạo dòng cho người chưa vào làm. Quý/năm chỉ tổng hợp bảng lương tháng đã lưu và loại các tháng trước ngày vào làm. Số nhân viên, nút Lưu và Excel dùng cùng phạm vi. Thiếu hoặc sai công tháng thì báo cần bổ sung trước khi lưu.

**Bảng lương → Xóa** mở màn hình xóa toàn công ty theo tháng/năm. Chọn kỳ, bấm **Mở bảng lương** để xem toàn bộ nhân viên, số bản ghi và tổng tiền; nút xóa yêu cầu xác nhận rõ kỳ và số lượng. Xóa cả kỳ trong một giao dịch, không chỉ nhân viên đang chọn; giữ các kỳ khác và công ngày, công tháng, nhân viên, phụ cấp, khen thưởng. Nếu dữ liệu hoặc số lượng thay đổi kể từ lúc mở thì dừng, yêu cầu mở lại trước khi xóa. Đổi tháng/năm lập tức bỏ danh sách cũ và khóa nút xóa cho tới khi tải đúng kỳ mới.

**Phụ cấp nhân viên → Thêm** dùng luồng theo kỳ như Bảng lương công ty: chọn tháng/năm, tự đọc ngày công, bậc thâm niên và dự án tham gia để xét các khoản theo quy định. Bảng xem trước phân biệt khoản đã có, khoản mới, không đủ điều kiện và thiếu công tháng. Lưu chỉ thêm khoản mới, không sửa khoản cũ hoặc bảng lương đã lưu; khi có nhân viên thiếu dữ liệu sẽ hỏi xác nhận trước khi lưu các khoản đủ điều kiện. Có Xuất Excel toàn công ty. Sửa/Xóa/Tìm kiếm vẫn thao tác trên các chứng từ phụ cấp đã lưu.

Chạy `database/21_PayrollRuleEligibilityAndProjectMembers.sql` trước khi dùng luồng Thêm bảng lương mới. Nhập **Mã nhân viên**, chọn tháng/năm: hồ sơ, CCT và tiền được tự điền; không nhập mã vào ô Tìm nhanh để lập lương. Thâm niên xét bậc cao nhất đủ tháng làm việc/ngày công; lễ/Tết xét lịch tháng/ngày, hiệu lực và điều kiện ngày công; chuyên cần xét cả nghỉ không phép. Các điều kiện có thể chỉnh tại Quy định phụ cấp/thưởng. Khoản đã có trong kỳ không tự tạo trùng. Có thể chọn dự án, quy định phụ cấp/thưởng và số tiền mới; chỉ khi lưu thành công mới tạo chứng từ và ghi nhận nhân viên tham gia dự án, không tạo phân công công việc. Các thao tác lưu cùng giao dịch; chưa đủ điều kiện hoặc kỳ đã có bảng lương thì không tạo thêm khoản. Xem thành viên tại chi tiết dự án trong Quản lý dự án.

Thống kê tổng hợp có vùng lọc riêng theo báo cáo: dự án (phòng ban/quản lý/trạng thái/ngân sách), lương (phòng ban/nhân viên/chi trả/phạt/thực nhận), tuyển mới (phòng ban/chức vụ/hoạt động), chấm công (phòng ban/nhân viên/tăng ca/ngày đi làm). Đổi báo cáo hoặc Xóa bộ lọc đưa các tiêu chí riêng về Tất cả; bộ lọc áp dụng cả số năm, số kỳ, bảng, biểu đồ và file xuất.

**Database đang dùng tên bảng tiếng Anh:** chạy duy nhất [database/19_VietnameseTableNames.sql](database/19_VietnameseTableNames.sql) trên database hiện có trước khi chạy bản ứng dụng này. Script dùng `sp_rename` trong giao dịch, không tạo lại bảng, không đổi cột hay dữ liệu; khóa chính/ngoại, index, default, sequence và metadata giữ nguyên. Chạy lại được; nếu cả tên cũ và tên mới cùng tồn tại thì dừng toàn bộ. Không chạy lại schema hoặc seed để đổi tên. Database mới tạo bằng các script đã cập nhật sẽ có tên bảng tiếng Việt ngay từ đầu. Bảng đối chiếu đầy đủ nằm trong [kiến trúc](docs/architecture.md#tên-bảng-tiếng-việt).

Khi thêm nhân viên hoặc nhập nhân viên từ Excel, DAO tự tạo hợp đồng không xác định thời hạn, lấy ngày bắt đầu và lương cơ bản từ hồ sơ nhân viên. Hai bản ghi được lưu trong cùng giao dịch; nếu tạo hợp đồng lỗi thì nhân viên cũng không được lưu. Sửa hồ sơ không tạo thêm hay ghi đè hợp đồng đã có. Với nhân viên cũ chưa có hợp đồng, chạy `database/13_EmployeeContractBackfill.sql`; script chạy lại không sinh trùng.

1. Cài .NET 10 SDK, SQL Server và IDE hỗ trợ .NET 10/WinForms.
2. Database hiện tại dùng khóa chuỗi như `Employee_ID = NV001`, `Department_ID = PB001`, `Payroll_ID = BL001`. Nếu đã có cấu trúc này thì dùng trực tiếp, không chạy lại các script schema cũ. Với database mới, chạy lần lượt `01_CreateDatabase.sql`, `02_SeedData.sql`, `03_ProjectManagement.sql`, `05_SalaryInformation.sql`, `07_HumanResourcesAndSettingsUpgrade.sql`, rồi `09_SingleBusinessKeys.sql` trong thư mục `database/`. Dữ liệu mẫu từ script 04 hoặc 06 cần nạp trước script 09.
3. Chạy thêm `database/14_PayrollSourceDetails.sql`, rồi `database/15_PenaltyRules.sql` sau script 09 (áp dụng cả database đang có dữ liệu). Các script bổ sung lý do phạt, ghi chú phụ cấp chức vụ, nguồn tính lương, bảng `QuyDinhPhat` và khóa ngoại `BangLuong.PenaltyRule_ID`; chạy lại không sinh trùng.
4. Mở PowerShell tại thư mục solution:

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
dotnet run --project tests/HumanResourceManagement.Tests
```

Hướng dẫn đọc code và kiểm thử SQL nằm trong [docs/project-management.md](docs/project-management.md).

Kiểm tra mở rộng trước demo (tự tạo và dọn database kiểm thử riêng, không ghi vào dữ liệu demo):

```powershell
$env:HRM_TEST_SQL_SERVER = '.\SQL0405'
dotnet run --project tests/HumanResourceManagement.Tests -- --demo-audit
```

Đối chiếu chỉ đọc các service với database đang cấu hình trong `HRM_CONNECTION_STRING`, tính thử công/lương và xuất kiểm tra Excel/PDF:

```powershell
dotnet run --project tests/HumanResourceManagement.Tests -- --live-read
```

Các tệp kiểm tra được lưu trong `tests/HumanResourceManagement.Tests/bin/Debug/net10.0/DemoAuditFiles` và không đưa lên Git. Nhập nhân viên từ Excel kiểm tra toàn bộ lô ở BUS rồi dùng một transaction trong DAO; lỗi kiểm tra hoặc SQL không để lại các dòng đã nhập dở dang. Hàm tổng hợp từ chấm công ngày vẫn đọc `STANDARD_WORK_HOURS` từ SQL Server; màn hình chấm công tháng cho nhập số trực tiếp. Khi sửa công tháng, cần tính lại bảng lương và lưu để cập nhật kết quả đã ghi trước đó.

Ô **Họ và tên** khớp nguyên từ hoặc cụm từ liên tiếp, không phân biệt hoa/thường: tìm `An` không trả về `Anh`, `Khang`, `Trang` hay phần họ `Thanh`. Có thể nhập `Văn An` để tìm cả cụm; tìm kiếm giữ phân biệt dấu tiếng Việt.

Nút **Xuất Excel** nằm cùng hàng **Lưu / Làm mới / Tải lại** và vẫn hiện trong chế độ tìm kiếm. Các bảng phòng ban, chức vụ, dự án, chi tiết, công việc, phân công, lương/chấm công/quy định và tham số xuất `.xlsx` từ đúng những dòng, cột và thứ tự đang hiển thị sau lọc. Với Main–Sub, mỗi bảng có nút xuất riêng; chưa chọn dòng Main thì bảng Sub xuất danh sách rỗng. File giữ trọn mô tả, giữ tiền là số, có tên cột, số bản ghi, bộ lọc và cố định hàng tiêu đề. Hồ sơ nhân viên tiếp tục dùng nút **Xuất Excel (.xls)** có sẵn, lấy đúng danh sách đã lọc.

Khi chọn **Thêm**, ô **Mã NV** tự hiện mã kế tiếp như `NV056` và chỉ cho xem. Mở lại chế độ Thêm hoặc bấm Làm mới không tiêu thụ mã; SQL Server sinh mã chính thức khi lưu để các lần thêm đồng thời không trùng nhau. Sau khi lưu, app thông báo mã đã tạo và cập nhật mã kế tiếp.

**Phòng ban** có hai bảng **Main–Sub**: bảng trên là danh sách phòng ban; chọn một dòng để bảng dưới hiện nhân viên thuộc phòng ban đó, kèm chức vụ, ngày vào làm, điện thoại, email và trạng thái. Bảng nhân viên chỉ xem; liên kết theo mã phòng ban trong BUS, dữ liệu đọc qua DAO dùng `MyConnection`. Chưa chọn phòng ban hoặc phòng ban bị lọc khỏi danh sách thì bảng nhân viên được xóa trống. **Tải lại** cập nhật cả hai nguồn dữ liệu. Bốn nút Thêm/Sửa/Xóa/Tìm kiếm nâng cao vẫn chuyển vùng nhập liệu và tô xanh lá chế độ đang chọn; chọn phòng ban để xem nhân viên dùng được ở cả bốn chế độ. Chế độ Thêm tự hiện mã `PB...` chỉ đọc, rồi bấm **Lưu phòng ban mới**. Sửa/Xóa yêu cầu chọn dòng và dùng **Lưu thay đổi** hoặc **Xác nhận xóa**. Bộ lọc có ô mã, tên, mô tả cùng tùy chọn khớp tất cả/ít nhất một/loại trừ. SQL Server vẫn sinh mã chính thức qua DAO dùng `MyConnection`; xem mã không làm tăng số.

**Chức vụ** cũng có bốn chế độ và mã `CV...` tự hiện, chỉ đọc. Form giữ tên, mô tả và phụ cấp chức vụ (đồng, tối đa hai chữ số thập phân). Tìm nâng cao lọc theo mã/tên/mô tả và khoảng phụ cấp; hai cận phụ cấp được xét cùng nhau khi kết hợp các tiêu chí. Sửa giữ nguyên mã, Xóa có bước xác nhận và tuân thủ ràng buộc tham chiếu trong database.

## Thông tin lương

Bấm **Thông tin lương** ở thanh bên sẽ mở thẳng **Bảng lương** trong vùng làm việc. Mười mục chuyển bằng tab phía trên, không qua màn hình chọn ô hoặc mở cửa sổ quản lý riêng. Các tab tải dữ liệu khi mở lần đầu và giữ nội dung đang nhập khi chuyển qua lại.

Mười màn hình Chấm công ngày, Chấm công tháng, Bảng lương, Quy định phụ cấp, Phụ cấp nhân viên, Quy định thưởng, Quy định phạt, Khen thưởng nhân viên, Trạng thái chấm công và Thông tin phạt đều có **Thêm / Sửa / Xóa / Tìm kiếm nâng cao**. Nút đang chọn màu xanh lá; các nút lưu/xác nhận nằm riêng bên dưới. Sửa/Xóa cần chọn dòng, Xóa chuyển thông tin sang chỉ đọc và có bước xác nhận. Mã `CC`, `CCT`, `BL`, `QDPC`, `PCNV`, `QDT`, `QDP`, `KT`, `TTCC` tự hiện và không cho nhập; SQL Server sinh mã chính thức khi lưu qua DAO dùng `MyConnection`.

Tab **Thông tin phạt** hiển thị các kỳ lương có tiền phạt, gồm mã bảng lương, mã/tên nhân viên, tháng/năm, quy định, số tiền, lý do, thực nhận và trạng thái bảng lương. **Thêm** chọn một bảng lương đã có và chưa bị phạt; **Sửa** đổi khoản phạt của kỳ được chọn; **Xóa** chỉ bỏ khoản phạt và hoàn lại tiền vào thực nhận, vẫn giữ bảng lương. Chọn quy định để gợi ý mức phạt; có thể nhập lý do cho nhiều lỗi và để không gắn quy định. Tìm kiếm hỗ trợ nhân viên, kỳ lương, khoảng tiền, lý do, quy định và trạng thái. Dữ liệu dùng chung các cột phạt trong `Payroll`, qua `PenaltyInfoForm → PenaltyInfoBUS → PenaltyInfoDAO → MyConnection`, không tạo thêm bảng hay mã phạt. Thay đổi chỉ cập nhật phần phạt, thực nhận và nguồn quy định; có kiểm tra bản ghi đã thay đổi để tránh ghi đè. Các tab đã mở cần bấm **Tải lại** để xem số tiền mới.

**Tính lương** và **Kiểm tra công** dùng ở chế độ Thêm/Sửa. Chấm công tháng cho gõ mã nhân viên có gợi ý và tự hiện tên; chọn số ngày đi làm (có nửa ngày), nhập số ngày nghỉ và giờ tăng ca. Ngày công chuẩn tự tính bằng số ngày trong tháng trừ Chủ nhật; ngày công tính lương = đi làm + nghỉ hưởng lương. BUS bắt buộc đi làm + nghỉ hưởng lương + nghỉ không lương = công chuẩn. Nghỉ có phép gồm nghỉ hưởng lương và nghỉ có phép không lương: có phép - hưởng lương + không phép = không lương. Sai tổng, mã NV không có hoặc trùng kỳ đều bị chặn; lưu trực tiếp số nhập, không cần và không ghi đè chấm công ngày. Tìm nâng cao nằm ngay trong form, hỗ trợ AND/OR/NOT. Tất cả màn hình tìm nâng cao dùng bố cục hai cột như Bảng lương: các trường riêng theo nội dung, danh sách chọn từ dữ liệu, khoảng số/ngày từ–đến, không dùng ô phép so sánh chung. Có thể chỉ nhập một cận hoặc bỏ trống tiêu chí. Chấm công ngày giữ hai bảng trạng thái–chấm công; bộ lọc nhân viên/mã/khoảng ngày luôn nằm trong trạng thái đang chọn. Tất cả bộ lọc xử lý `ArrayList` tại BUS.

Riêng **Bảng lương → Tìm kiếm nâng cao** có tháng, năm, quý, trạng thái chi trả, có/không phạt, mã nhân viên, lý do phạt cùng hai khoảng **Tiền phạt từ/đến** và **Lương thực nhận từ/đến**. **Lý do phạt** là danh sách chọn từ quy định phạt trong DB, kèm Tất cả lý do, Nhiều lỗi trong kỳ và Khác / không gắn quy định. Chọn một quy định vẫn tìm được bảng lương có quy định đó cùng các lỗi khác; nhiều lần cùng một lỗi cũng thuộc Nhiều lỗi trong kỳ. Có thể chỉ nhập một đầu: lương từ 10 triệu hoặc lương đến 20 triệu; nhập cả hai để lọc trong khoảng, gồm cả hai mốc. Ví dụ: tháng 11, năm 2026, trạng thái Chờ chi trả, Có tiền phạt và lương 10–20 triệu. Tháng/năm/quý là một tiêu chí kỳ; mỗi cặp cận tiền là một khoảng khi ghép OR. Tìm nhanh tiếp tục thu hẹp kết quả; Xóa bộ lọc xóa cả tìm nhanh. Có thể nhập `100000`, `100.000` hoặc số lẻ `100.000,25`.

Trong **Bảng lương**, chọn dòng rồi bấm **Xem chi tiết**. Tab **Tổng quan** hiển thị mã chứng từ, mã và tên dự án, quy định, lý do và số tiền của từng chứng từ ngay cạnh khoản lương; cuộn xuống để xem đầy đủ. Tab **Nguồn từng khoản** vẫn cho chọn từng khoản để xem bằng bảng riêng. **Nhấp đúp từng ô tiền hoặc ngày công** mở pop-up riêng với cùng chi tiết nguồn; lương thực nhận hiện phép tính và từng khoản cộng/trừ. Cột Thưởng lễ/Tết hiện đang gồm cả thưởng không gắn dự án như chuyên cần; chi tiết hiển thị đúng tên khoản thực tế. Nhập **Lý do phạt** khi lưu khoản phạt và ghi chú phụ cấp chức vụ khi điều chỉnh.

Nguồn tính được lưu cùng bảng lương ở mỗi lần Thêm/Sửa, nên thay đổi chứng từ sau đó không làm thay đổi phần giải thích đã lưu. Với bảng lương cũ chưa có nguồn, pop-up ghi rõ đang đối chiếu chứng từ hiện tại và báo nếu tổng khác số tiền đã lưu. Tiền phạt cũ chưa ghi lý do sẽ hiển thị thiếu thông tin; cần bổ sung lý do thực tế, không suy đoán từ ngày nghỉ.

Tab **Quy định phạt** quản lý mã `QDP`, tên, lý do/mô tả, mức tiền và ngày hiệu lực. Script 15 tạo bốn quy định minh họa: đi trễ dưới 30 phút (100.000đ), từ 30 phút (200.000đ), về sớm không có phép (150.000đ), không tuân thủ nội quy (300.000đ). Trong **Bảng lương**, chọn quy định để điền mức tiền và lý do; có thể điều chỉnh khoản áp dụng và ghi rõ lý do thực tế. Chọn **Không chọn / nhập tiền phạt thủ công** để lưu khoản không gắn quy định. Quy định chưa có hiệu lực trong kỳ sẽ bị từ chối; quy định đang được bảng lương tham chiếu không xóa được. Bản lương cũ giữ nguyên số tiền và chưa tự gán quy định. Chi tiết, PDF và Excel hiển thị mã/tên quy định cùng mức tham khảo đã lưu.

Để bổ sung lý do cho bộ dữ liệu mẫu đã nạp từ script 10/11, chạy `database/16_PenaltyReasonSeed.sql` sau script 15. Script thêm quy định **Nghỉ không phép — 100.000đ/ngày**, chỉ gắn lý do khi công ngày, công tháng và khoản phạt khớp công thức tạo mẫu. Lý do ghi rõ số ngày, ngày nghỉ và nguồn minh họa. Riêng `BL004` được bổ sung tình huống **Vi phạm nội quy mức nhắc nhở** theo yêu cầu, đánh dấu rõ là minh họa, áp dụng mức đã nhập 100.000đ. Script giữ tiền phạt, lương thực nhận, lý do đã nhập và bản chụp nguồn; chạy lại không tạo trùng.

Script `database/17_PenaltySampleEmployees.sql` bổ sung **120 nhân viên trước đó chưa bị phạt**, loại trừ **NV501**, mỗi người một kỳ trong 09–11/2026. Có 10 nhóm, mỗi nhóm 12 người: đi trễ nhẹ/nặng, về sớm, nghỉ không phép, nhiều lỗi kết hợp, nghỉ hai ngày, vi phạm nội quy. Mỗi lỗi ghi mã quy định, mã công ngày, ngày lỗi và tiền riêng. Khi nhiều loại lỗi, `PenaltyRule_ID` để trống và lý do liệt kê đầy đủ từng mã; tổng phạt là tổng các lỗi. Script điều chỉnh giờ/trạng thái công ngày, tổng hợp lại công tháng, bỏ thưởng chuyên cần khi không còn đủ điều kiện và tính lại lương theo công thức BUS. Các khoản phạt cũ và NV501 giữ nguyên. Chạy lại nhận diện danh sách đã có trong metadata `HRM_PenaltyDemo120` của bảng Payroll, không tăng thêm 120 người hoặc chèn dấu kỹ thuật vào lý do.

Chạy `database/18_PenaltyReasonDisplay.sql` để bỏ nhãn tạo dữ liệu khỏi các lý do và mô tả quy định của bản đã nạp. Script chuyển danh sách 120 người sang metadata, giữ nguyên số tiền và giữ xuất xứ giả lập trong `HRM_PenaltyDataOrigin`. Đây là thay đổi trình bày, không biến dữ liệu tạo phục vụ đồ án thành chứng từ sự kiện thực tế.

Trong cửa sổ **Xem chi tiết**, bấm **Xuất PDF** hoặc **Xuất Excel** cạnh nút Đóng rồi chọn nơi lưu. PDF chứa thông tin nhân viên, kỳ lương, từng khoản tiền cùng giải thích và tự ngắt trang khi có nhiều dự án. Excel `.xlsx` có hai trang **TongQuan** và **ChungTuNguon**, giữ số tiền dạng số, đầy đủ mã chứng từ, dự án và lý do. Cả hai dùng đúng dữ liệu đã nạp trong cửa sổ, giữ cảnh báo đối chiếu của bản ghi cũ.

Trong **Bảng lương → Xem chi tiết**, chọn **Theo tháng** để xem bản lương đang chọn, hoặc **Theo năm** để đối chiếu các tháng của cùng nhân viên trong năm đó. Màn hình Bảng lương bên ngoài giữ nguyên. Bảng năm có mỗi tháng một cột kèm mã BL, mỗi khoản lương/thưởng/phụ cấp/phạt một dòng; tổng kết năm và phân loại chi trả đặt riêng bên dưới. Có thể cuộn ngang khi nhiều tháng. Tổng hợp dùng toàn bộ các tháng đã tải, kể cả khi danh sách ngoài đang lọc một tháng; hiện số tháng đã có trên 12, các tháng còn thiếu và tổng ngày công. Lương theo công được suy ra từ tiền đã lưu từng tháng; mức lương cơ bản tham chiếu không phải tiền cả năm. PDF/Excel xuất đúng tab tháng/năm đang xem và tách từng khoản theo từng tháng; phần Nguồn từng khoản tiếp tục dành cho bảng lương tháng.

Các bộ lọc nâng cao trên 16 màn hình WinForms dùng chung bố cục và cách nhập với Bảng lương. Danh sách trạng thái/loại/ưu tiên lọc đúng lựa chọn, tránh chọn Hoàn thành nhưng lấy cả Chưa hoàn thành. Số tiền nhận `100000`, `100.000`, `100.000,25`; ngày lọc cần tích dấu chọn. Enter áp dụng lọc; Xóa bộ lọc đưa các ô về trống/Tất cả. Tìm nhanh luôn thu hẹp kết quả nâng cao; Main–Sub vẫn giới hạn trong dự án/trạng thái đang chọn. Quy tắc chặn tháng tương lai khi Thêm không áp dụng cho tìm kiếm.

| Màn hình | Các tiêu chí riêng chính |
|---|---|
| Công tháng | Mã công, nhân viên, tháng/năm, công chuẩn/đi làm/các loại nghỉ/tăng ca/công tính lương từ–đến |
| Phụ cấp nhân viên | Mã khoản, nhân viên, quy định, dự án/không gắn dự án, trạng thái, tiền và ngày bắt đầu/kết thúc từ–đến, lý do |
| Khen thưởng nhân viên | Mã khoản, nhân viên, quy định, dự án/không gắn dự án, trạng thái, tiền/ngày thưởng từ–đến, lý do |
| Quy định phụ cấp/thưởng/phạt | Mã, tên quy định, mức tiền, công tối thiểu/điều kiện (nếu có), ngày hiệu lực (nếu có), mô tả |
| Nhân viên, phòng ban, chức vụ | Giữ các trường hồ sơ/danh mục; nhóm lương/phụ cấp và ngày vào làm thành khoảng từ–đến |
| Dự án, chi tiết, công việc, phân công | Mã/tên, các liên kết phù hợp, trạng thái/loại/ưu tiên, khoảng ngân sách/phụ cấp/thưởng/tiến độ/điểm/ngày tương ứng |
| Công ngày và trạng thái chấm công | Mã, chọn nhân viên hoặc tên trạng thái, khoảng ngày hoặc mô tả tương ứng |

Trong **Phụ cấp nhân viên** và **Khen thưởng nhân viên**, chọn một dòng rồi bấm **Xem chi tiết** cạnh Thêm/Sửa/Xóa. Popup chỉ đọc hiện mã khoản, mã/tên nhân viên, mã/tên dự án (nếu có), thời gian, trạng thái và lý do. Số tiền đã ghi nhận hiển thị riêng với mức, điều kiện và mô tả quy định hiện hành. Nút dùng được sau tìm kiếm; không chọn dòng hoặc lọc không có kết quả thì nút bị khóa.

Sau khi database đã dùng khóa chuỗi theo script 09, mở **Thông tin lương** trên WinForms. Các mã chấm công, phụ cấp, thưởng và bảng lương được SQL Server tự sinh khi lưu.

1. Trong **Chấm công ngày**, gõ mã/tên nhân viên có gợi ý (hoặc bấm **…**), chọn **Trạng thái** ngay trong phần nhập, điền ngày/giờ rồi lưu. Mã `CC...` vẫn tự sinh. Nhập mã chính xác có thể lưu trực tiếp; tên trùng phải chọn đúng mã. Danh sách trạng thái phía trên dùng để lọc bảng dưới và làm trạng thái mặc định khi Thêm; đổi trạng thái trong ô nhập không xóa nhân viên/ngày/giờ đang điền. Khi Sửa, ô trạng thái nạp đúng giá trị đã lưu và cho chọn lại.
2. Trong **Chấm công tháng**, nhập mã nhân viên hoặc chọn gợi ý, chọn tháng/năm; công chuẩn tự hiện. Chọn số ngày đi làm, nhập các ngày nghỉ và giờ tăng ca. Xem tổng ngày/chuẩn, bấm **Kiểm tra công** nếu cần rồi **Lưu**. Ví dụ tháng 9/2026 có 26 công: đi làm 23, nghỉ hưởng lương 1, nghỉ không lương 2, nghỉ có phép 2 (gồm 1 có lương và 1 không lương), nghỉ không phép 1 → công tính lương 24.
3. Tạo quy định phụ cấp/thưởng và các khoản của nhân viên nếu phát sinh.
4. Trong **Bảng lương**, gõ mã CCT hoặc gõ mã/tên nhân viên, kỳ công rồi chọn dòng gợi ý có mã CCT và tháng/năm. Ví dụ: `CCT001`; gõ `NV001` để chọn một kỳ cụ thể. Các ô chưa điền có ví dụ/hướng dẫn; phụ cấp và tiền phạt có ví dụ tiền, nhập 0 nếu không có. Lương cơ bản lấy từ Hồ sơ nhân viên. Nhập phụ cấp chức vụ và tiền phạt, rồi bấm **Tính lương** để xem trước hoặc **Lưu**. Sửa nội dung ô CCT sẽ xóa kết quả xem trước cũ; mã không có hoặc chưa chọn rõ kỳ bị chặn khi tính/lưu.

Ô **Tháng** và **Năm** trong Bảng lương cho nhập trực tiếp, có ví dụ khi trống. Chọn CCT sẽ điền sẵn kỳ; có thể sửa tháng (1–12) và năm (1753–9999), quý tự tính theo tháng. Khi tính/lưu sau đổi kỳ, giao diện chọn đúng CCT của cùng nhân viên trong kỳ mới và cập nhật ô CCT; nếu kỳ đó chưa có công thì báo lỗi. Đổi kỳ xóa kết quả lương xem trước cũ; không sửa dữ liệu chấm công đã lưu.

Khi **Thêm mới**, `CreationPeriodValidation` trong BUS chặn kỳ thực tế vượt **tháng hiện tại theo giờ Việt Nam**; tháng hiện tại và tháng cũ vẫn được thêm. So cả năm/tháng, không gắn cố định mốc thời gian. Giới hạn theo tháng nên ngày cuối tháng hiện tại vẫn hợp lệ, kể cả khi chưa đến ngày đó. Quy tắc dùng chung cho WinForms, Web/API và nhập nhân viên từ Excel; không áp dụng cho Sửa, tìm kiếm/thống kê hoặc dữ liệu đã lưu.

| Nhóm dữ liệu | Quy tắc khi thêm |
|---|---|
| Chấm công tháng (nhập tay/tổng hợp), bảng lương | Chặn tháng/năm tương lai |
| Chấm công ngày, thưởng nhân viên, ngày vào làm (cả nhập lô Excel), ngày phân công | Chặn ngày thuộc tháng tương lai |
| Ngày kết thúc thực tế dự án, ngày hoàn thành thực tế công việc/phân công | Nếu nhập thì chặn tháng tương lai |
| Lịch bắt đầu dự kiến, hạn hoàn thành dự án/công việc/phân công | Cho phép tương lai |
| Thời hạn phụ cấp và ngày hiệu lực quy định thưởng/phạt | Cho phép lập trước ở tương lai |
| Ngày sinh; danh mục không có kỳ/ngày nhập | Giữ kiểm tra tuổi và quy tắc hiện có |

Quy tắc demo trong BUS:

- `Có mặt` hoặc `Đi làm` tính một ngày làm. Giờ vượt 8 giờ/ngày được ghi nhận là tăng ca, có hỗ trợ ca qua nửa đêm. `Nghỉ hưởng lương` tính thêm vào công hưởng lương. `Nghỉ có phép` được tính là nghỉ không lương nếu dùng đúng tên trạng thái này. `Nghỉ không phép` thuộc nhóm nghỉ không lương. Trạng thái khác cần được bổ sung quy tắc trước khi tổng hợp.
- Lương thực nhận = lương cơ bản hiện hành × công tính lương / công chuẩn + thưởng + phụ cấp − phạt. BUS lấy CurrentBaseSalary từ hồ sơ nhân viên, cộng thưởng ghi trong kỳ và phụ cấp còn hiệu lực. Bảng lương đã lưu giữ nguyên số tiền; tính lại kỳ cũ sẽ dùng mức lương hiện hành trong hồ sơ. Khoản có dự án được xếp vào nhóm dự án. Giờ tăng ca hiện dùng để xem tổng công, chưa quy đổi thành tiền.
- Mã bản ghi do SQL Server sinh. Công chuẩn, công tính lương và tiền thực nhận tự tính; các thành phần công tháng được nhập/chọn. Các màn hình lương dùng `AND`, `OR`, `NOT`; Bảng lương có bộ lọc nhiều tiêu chí riêng, các màn hình còn lại giữ bộ lọc tương ứng.

Với database mới, có thể nạp `database/06_DemoSeed.sql` sau script `03` và trước script `09`. Database local đã có dữ liệu thì dùng trực tiếp các bản ghi hiện tại.

Để mở rộng bộ dữ liệu đã chuyển sang khóa chuỗi, sao lưu database rồi chạy [database/10_ExpandedDemoSeed.sql](database/10_ExpandedDemoSeed.sql). Script bổ sung lên **165 nhân viên, 165 hợp đồng, 20 phòng ban, 8 chức vụ và 40 dự án**; mỗi dự án có 3 chi tiết, mỗi chi tiết có 2 công việc, mỗi công việc có 3 người được phân công. Dữ liệu là giả lập, email dùng miền `.example`. Script giữ bản ghi hiện có, bổ sung các ngày còn thiếu theo lịch thứ Hai–thứ Bảy trong **09–11/2026**, tổng hợp lại công tháng và tính lại bảng lương theo công thức BUS hiện tại (lương cơ bản từ hồ sơ nhân viên, tăng ca chỉ thống kê giờ). Phụ cấp chức vụ, tiền phạt và trạng thái đã nhập trong bảng lương cũ được giữ; số tiền thực nhận được cập nhật theo dữ liệu công, thưởng và phụ cấp mới. Chạy lại không sinh trùng. Các danh mục quy định và tham số hệ thống giữ nguyên.

Để nâng tiếp từ bộ 165 nhân viên lên **500 nhân viên, 500 hợp đồng, 55 phòng ban và 90 dự án**, sao lưu database rồi chạy [database/11_Expanded500DemoSeed.sql](database/11_Expanded500DemoSeed.sql) sau script 10. Bộ mới giữ 8 chức vụ, có 270 chi tiết dự án, 540 công việc, 4 người/công việc (2.160 phân công). Cả 55 phòng đều có nhân viên và ít nhất một dự án. Công ngày, công tháng, phụ cấp, thưởng và bảng lương kỳ 09–11/2026 được bổ sung, tính lại theo cùng quy tắc trên. Script chạy lại không sinh trùng; sau khi mở rộng lên 500 người, không chạy lại script 10 vì mục tiêu của script 10 là bộ 165 người.

Đợt **thêm 500 nhân viên mới có đủ lịch sử lương 05/2025–11/2026** dùng `database/22_New500EmployeesPayrollHistory.sql`, sau migration 21. Chạy bằng `sqlcmd -S .\SQL0405 -d HumanResourceManagement -E -C -b -f 65001 -v Apply=0 -i database/22_New500EmployeesPayrollHistory.sql` để xem kế hoạch; đổi `Apply=1` để nạp sau khi sao lưu. Đợt này thêm 500 người, 500 hợp đồng, 248.000 công ngày, 9.500 công tháng và 9.500 bảng lương; trên SQL0405 đã nạp thành NV502–NV1001, tổng 1.001 nhân viên và 10.996 bảng lương. Mỗi người mới có 8 tháng năm 2025 và 11 tháng năm 2026; ngày vào làm trước 05/2025, công thứ Hai–thứ Bảy, nghỉ phép hưởng lương vẫn đủ công tính lương. Phụ cấp/thưởng xét điều kiện và ngày hiệu lực hiện có, không tự gán dự án hoặc lỗi phạt; từng bảng lương mới lưu nguồn chi tiết. Script chỉ bổ sung, kiểm tra dữ liệu cũ nguyên vẹn trước khi commit, chạy lại thêm 0 bản ghi. Bản sao trước đợt nạp ở `output/database-backups/` được loại khỏi Git. Không chạy lại seed 10/11 sau khi đã vượt mục tiêu 500 nhân viên của các seed đó.

Đợt **thêm 2.000 dự án** dùng [database/23_New2000Projects.sql](database/23_New2000Projects.sql), sau migration 21. Chạy `sqlcmd -S .\SQL0405 -d HumanResourceManagement -E -C -b -f 65001 -v Apply=0 -i database/23_New2000Projects.sql` để xem kế hoạch; đổi `Apply=1` để nạp sau khi sao lưu. Mỗi dự án có 3 chi tiết, 6 công việc, 4 thành viên cùng phòng và 24 phân công. Dự án phân bổ trong 2024–2026, ngày bắt đầu không sớm hơn ngày vào làm của thành viên; trạng thái/tiến độ theo mốc 05/12/2026. Trên SQL0405 đã thêm DA091–DA2090, nâng tổng lên 2.090 dự án, 6.270 chi tiết, 12.540 công việc, 50.160 phân công và 8.000 lượt thành viên. Script chỉ thêm nhóm dữ liệu dự án, không sửa hoặc tự lưu bảng lương; kiểm tra dữ liệu cũ trước khi commit và chạy lại không tạo trùng. Bản sao trước đợt nạp nằm trong `output/database-backups/`, được loại khỏi Git.

Sau đợt 23, dùng [database/24_SpreadProjectDates.sql](database/24_SpreadProjectDates.sql) để rải lại lịch DA091–DA2090 theo lịch sử nhóm 500 nhân viên mới. Chạy cùng lệnh `sqlcmd` như trên, thay tên file bằng `database/24_SpreadProjectDates.sql`; `Apply=0` xem trước, `Apply=1` cập nhật sau sao lưu. Lịch hiện tại có 412 ngày bắt đầu khác nhau trong 01/05/2025–30/11/2026; thời hạn cuối cùng là 21/02/2027. Mỗi dự án có 3 giai đoạn dài 18–32 ngày, mỗi giai đoạn khảo sát trước rồi triển khai. Ngày vào nhóm, giao việc, bắt đầu, hoàn thành, tiến độ và trạng thái được đồng bộ; không ai làm việc trước ngày vào làm. Giữ nguyên mã, nhân viên tham gia, số lượng và bảng lương; dừng nếu dự án đã phát sinh chứng từ phụ cấp/thưởng. Cả 500 người mới vẫn có dự án; chạy lại không đổi dòng nào.

Dữ liệu **chấm công mẫu đủ tháng 12/2026** dùng [database/25_December2026Attendance.sql](database/25_December2026Attendance.sql). Chạy bằng `sqlcmd -S .\SQL0405 -d HumanResourceManagement -E -C -b -f 65001 -v Apply=0 -i database/25_December2026Attendance.sql` để xem kế hoạch, đổi `Apply=1` để nạp sau sao lưu. Đợt này có 999 nhân viên đang làm việc, 27 ngày công chuẩn theo lịch thứ Hai–thứ Bảy: 26.973 công ngày và 999 công tháng, gồm đi làm, nghỉ hưởng lương, nghỉ có phép không hưởng lương, nghỉ không phép và một số ca tăng 2 giờ. Đây là dữ liệu giả lập cả tháng, bao gồm các ngày sau thời điểm nạp 07/12/2026. Công tháng khớp cách tổng hợp trong BUS; script không ghi đè công cũ và chạy lại không sinh trùng. Không tự thêm bảng lương, phụ cấp, thưởng hay phạt. Trong app chọn 12/2026, **Tải lại → Tính lương** để xem bản tính tạm; chỉ **Lưu** mới ghi lương và các khoản mới.

## Màn hình thống kê tổng hợp

Với dữ liệu ngày nghỉ không lương đã được xác nhận là nghỉ nửa ngày, chạy `database/20_HalfDayUnpaidAttendance.sql` để chuyển các giờ `00:00–00:00` của riêng trạng thái này thành ca sáng `08:00–12:00`. Giữ nguyên các ngày Đi làm và các loại nghỉ khác. Tổng hợp công theo giờ làm chuẩn trong tham số hệ thống: 4/8 giờ tính 0,5 công đi làm và 0,5 ngày nghỉ không lương; `00:00–00:00` vẫn được hiểu là nghỉ cả ngày. Script không sửa công tháng nhập tay hoặc bảng lương đã lưu; cần tổng hợp/lưu lại kỳ tương ứng nếu muốn cập nhật các số đã chốt.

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

Mở `http://localhost:5080` để vào bảng lương công ty giống app: chọn tháng/quý/năm, tính tạm toàn công ty, bấm Lưu mới ghi DB; xóa cả kỳ theo tháng/năm, tìm nâng cao, gợi ý mã–tên nhân viên, chi tiết và Excel. Web dùng **ASP.NET Core Razor Pages**: `Pages/Payroll.cshtml` dựng giao diện và `Pages/Payroll.cshtml.cs` xử lý GET/POST bằng C#, giữ cách tổ chức của mẫu Web_CSharp và dùng chung BUS → DAO → MyConnection với WinForms. Chi tiết luồng và cách kiểm tra tại [docs/web-api.md](docs/web-api.md). Các API vẫn gọi riêng bằng `Web/Web.http`; `GET /health` chỉ kiểm tra tiến trình.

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
