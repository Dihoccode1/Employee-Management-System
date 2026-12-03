# Kiến trúc

Ứng dụng dùng ba project GUI, BUS, DAO và một project Web dùng chung BUS/DAO. File đặt trực tiếp trong từng lớp theo cách tổ chức của Pharma-Pos. Model nằm trong DAO; các file hỗ trợ nằm trực tiếp trong project sử dụng chúng.

Luồng WinForms: GUI → BUS → DAO → MyConnection → SQL Server.

Luồng giao diện web: trình duyệt → Razor Pages (`BangLuong.cshtml` + `BangLuong.cshtml.cs`) → BUS → DAO → MyConnection → SQL Server. Các Web API Controller tiếp tục dùng chung BUS/DAO cho những request JSON.

ProjectReference: GUI → BUS, Web → BUS, BUS → DAO. DAO dùng Microsoft.Data.SqlClient; model trong DAO không chứa giao diện. GUI và Web trao đổi model qua các service BUS, không viết SQL trong form hoặc controller.

## Khóa dữ liệu theo SQL Server hiện tại

Model dùng `Id` kiểu `string` cho khóa chính, ví dụ `Employee.Id = "NV001"`. Các khóa ngoại cũng là chuỗi, ví dụ `Employee.DepartmentId = "PB001"`; mỗi model chỉ có một mã chính, không có thêm `EmployeeCode` hoặc `ContractCode` song song. DAO ánh xạ các thuộc tính này đến đúng tên cột trong database.

| Bảng | Khóa chính | Ví dụ |
|---|---|---|
| Employees | Employee_ID | NV001 |
| Departments | Department_ID | PB001 |
| Positions | Position_ID | CV001 |
| Contracts | Contract_ID | HD001 |
| Projects | Project_ID | DA001 |
| ProjectDetails | ProjectDetail_ID | CTDA001 |
| ProjectTasks | Task_ID | CVIEC001 |
| Assignments | Assignment_ID | PC001 |
| AttendanceStatuses | AttendanceStatus_ID | TTCC001 |
| Attendance | Attendance_ID | CC001 |
| MonthlyAttendance | MonthlyAttendance_ID | CCT001 |
| Payroll | Payroll_ID | BL001 |
| SeniorityAllowanceRules | AllowanceRule_ID | QDPC001 |
| EmployeeSeniorityAllowances | EmployeeAllowance_ID | PCNV001 |
| RewardRules | RewardRule_ID | QDT001 |
| EmployeeRewards | EmployeeReward_ID | KT001 |
| SystemParameters | Parameter_ID | MIN_BASE_SALARY |

SQL Server sinh mã khi thêm mới; GUI gửi Ma rỗng và nhận lại mã vừa lưu. Riêng tham số hệ thống dùng thuộc tính `Ma` ánh xạ duy nhất đến `Parameter_ID`. Database cũ dùng khóa số được chuyển bằng `co_so_du_lieu/09_KhoaNghiepVuDuyNhat.sql` sau script 07; database đã có `Employee_ID` được script 09 bỏ qua.

## File theo từng thực thể

Mỗi thực thể có ba file xử lý chính và một model. Các đường dẫn dưới đây tính từ thư mục gốc repository:

| Thực thể/nhóm | GUI | BUS | DAO | Model trong DAO |
|---|---|---|---|---|
| Nhân sự/Nhân viên | GUI/ManHinhNhanVien.cs | BUS/NhanVienBUS.cs | DAO/NhanVienDAO.cs | DAO/NhanVien.cs |
| Nhân sự/Phòng ban | GUI/ManHinhPhongBan.cs | BUS/PhongBanBUS.cs | DAO/PhongBanDAO.cs | DAO/PhongBan.cs |
| Nhân sự/Chức vụ | GUI/ManHinhChucVu.cs | BUS/ChucVuBUS.cs | DAO/ChucVuDAO.cs | DAO/ChucVu.cs |
| Dự án | GUI/ManHinhDuAn.cs | BUS/DuAnBUS.cs | DAO/DuAnDAO.cs | DAO/DuAn.cs |
| Chi tiết dự án | GUI/ManHinhChiTietDuAn.cs | BUS/ChiTietDuAnBUS.cs | DAO/ChiTietDuAnDAO.cs | DAO/ChiTietDuAn.cs |
| Công việc dự án | GUI/ManHinhCongViecDuAn.cs | BUS/CongViecDuAnBUS.cs | DAO/CongViecDuAnDAO.cs | DAO/CongViecDuAn.cs |
| Phân công | GUI/ManHinhPhanCong.cs | BUS/PhanCongBUS.cs | DAO/PhanCongDAO.cs | DAO/PhanCong.cs |
| Trạng thái chấm công | GUI/ManHinhTrangThaiChamCong.cs | BUS/TrangThaiChamCongBUS.cs | DAO/TrangThaiChamCongDAO.cs | DAO/TrangThaiChamCong.cs |
| Chấm công ngày | GUI/ManHinhChamCong.cs | BUS/ChamCongBUS.cs | DAO/ChamCongDAO.cs | DAO/ChamCong.cs |
| Chấm công tháng | GUI/ManHinhChamCongThang.cs | BUS/ChamCongThangBUS.cs | DAO/ChamCongThangDAO.cs | DAO/ChamCongThang.cs |
| Bảng lương | GUI/ManHinhBangLuong.cs | BUS/BangLuongBUS.cs | DAO/BangLuongDAO.cs | DAO/BangLuong.cs |
| Thông tin phạt (dữ liệu từ Payroll) | GUI/ManHinhThongTinPhat.cs | BUS/ThongTinPhatBUS.cs | DAO/ThongTinPhatDAO.cs | DAO/ThongTinPhat.cs |
| Quy định phụ cấp | GUI/ManHinhQuyDinhPhuCapThamNien.cs | BUS/QuyDinhPhuCapThamNienBUS.cs | DAO/QuyDinhPhuCapThamNienDAO.cs | DAO/QuyDinhPhuCapThamNien.cs |
| Phụ cấp nhân viên | GUI/ManHinhPhuCapNhanVien.cs | BUS/PhuCapNhanVienBUS.cs | DAO/PhuCapNhanVienDAO.cs | DAO/PhuCapNhanVien.cs |
| Quy định thưởng | GUI/ManHinhQuyDinhThuong.cs | BUS/QuyDinhThuongBUS.cs | DAO/QuyDinhThuongDAO.cs | DAO/QuyDinhThuong.cs |
| Khen thưởng nhân viên | GUI/ManHinhKhenThuongNhanVien.cs | BUS/KhenThuongNhanVienBUS.cs | DAO/KhenThuongNhanVienDAO.cs | DAO/KhenThuongNhanVien.cs |
| Tham số hệ thống | GUI/ManHinhThamSoHeThong.cs | BUS/ThamSoHeThongBUS.cs | DAO/ThamSoHeThongDAO.cs | DAO/ThamSoHeThong.cs |

## Trách nhiệm

- GUI: các màn hình thực thể, ManHinhChinh, form tra cứu, control dùng chung và ChuongTrinh.cs.
- BUS: kiểm tra dữ liệu, xử lý nghiệp vụ, tìm kiếm trên ArrayList, tính công/lương, Excel/PDF và thống kê. BoTaoDichVu tạo các service và DAO bằng cùng cấu hình kết nối.
- DAO: các model dữ liệu, lớp truy cập SQL, interface DAO, truy vấn hỗ trợ và MyConnection.cs. Mỗi truy vấn mở và giải phóng kết nối, truyền dữ liệu đầu vào qua tham số SQL.
- Web: một trang bảng lương tại Pages/BangLuong.cshtml; TrangBangLuong xử lý GET/POST trong BangLuong.cshtml.cs và gọi cùng BangLuongBUS với WinForms. Pages/Shared chứa layout và partial, wwwroot chỉ chứa CSS/JS hỗ trợ giao diện.

Namespace chính là GUI, BUS, DAO. Web dùng các namespace Web.Pages, Web.DieuKhien, Web.CauHinh, Web.MoRong và Web.MoHinh.

AttendanceForm giữ hai ListView liên kết theo trạng thái. AttendanceStatusForm quản lý riêng thêm/sửa/xóa trạng thái. Các lớp nền, helper và interface vẫn là file hỗ trợ trong ba lớp.

Các nhóm HumanResources, ProjectManagement, SalaryInformation dùng để phân công nghiệp vụ và đối chiếu ERD. Danh sách file được đặt phẳng để dễ tìm. Xem [ERD](diagrams/ERD_QLNS.drawio) và [hướng dẫn dự án](quan-ly-du-an.md).

bin/ và obj/ là sản phẩm build, được Git bỏ qua và ẩn trong Explorer của VS Code. Việc tổ chức lại source không thay đổi bảng, thuộc tính hoặc dữ liệu SQL Server.
