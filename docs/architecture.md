# Kiến trúc

Ứng dụng dùng ba project GUI, BUS, DAO và một project Web dùng chung BUS/DAO. File đặt trực tiếp trong từng lớp theo cách tổ chức của Pharma-Pos. Model nằm trong DAO; các file hỗ trợ nằm trực tiếp trong project sử dụng chúng.

Luồng WinForms: GUI → BUS → DAO → MyConnection → SQL Server.

Luồng giao diện web: trình duyệt → Razor Pages (`Payroll.cshtml` + `Payroll.cshtml.cs`) → BUS → DAO → MyConnection → SQL Server. Các Web API Controller tiếp tục dùng chung BUS/DAO cho những request JSON.

ProjectReference: GUI → BUS, Web → BUS, BUS → DAO. DAO dùng Microsoft.Data.SqlClient; model trong DAO không chứa giao diện. GUI và Web trao đổi model qua các service BUS, không viết SQL trong form hoặc controller.

## Tên bảng tiếng Việt

Tên bảng dùng tiếng Việt không dấu. Tên cột, dữ liệu, mã bản ghi, sequence và ràng buộc giữ nguyên. Database đang dùng tên tiếng Anh chuyển tại chỗ bằng `database/19_VietnameseTableNames.sql`; các script schema/seed hiện tại dùng tên mới.

| Tên cũ | Tên mới |
|---|---|
| Departments | PhongBan |
| Positions | ChucVu |
| Employees | NhanVien |
| Contracts | HopDong |
| SystemParameters | ThamSoHeThong |
| Projects | DuAn |
| ProjectDetails | ChiTietDuAn |
| ProjectTasks | CongViec |
| Assignments | PhanCong |
| AttendanceStatuses | TrangThaiChamCong |
| Attendance | ChamCongNgay |
| MonthlyAttendance | ChamCongThang |
| SeniorityAllowanceRules | QuyDinhPhuCap |
| EmployeeSeniorityAllowances | PhuCapNhanVien |
| RewardRules | QuyDinhKhenThuong |
| EmployeeRewards | KhenThuongNhanVien |
| Payroll | BangLuong |
| PenaltyRules | QuyDinhPhat |

## Khóa dữ liệu theo SQL Server hiện tại

Model dùng `Id` kiểu `string` cho khóa chính, ví dụ `Employee.Id = "NV001"`. Các khóa ngoại cũng là chuỗi, ví dụ `Employee.DepartmentId = "PB001"`; mỗi model chỉ có một mã chính, không có thêm `EmployeeCode` hoặc `ContractCode` song song. DAO ánh xạ các thuộc tính này đến đúng tên cột trong database.

| Bảng | Khóa chính | Ví dụ |
|---|---|---|
| NhanVien | Employee_ID | NV001 |
| PhongBan | Department_ID | PB001 |
| ChucVu | Position_ID | CV001 |
| HopDong | Contract_ID | HD001 |
| DuAn | Project_ID | DA001 |
| ChiTietDuAn | ProjectDetail_ID | CTDA001 |
| CongViec | Task_ID | CVIEC001 |
| PhanCong | Assignment_ID | PC001 |
| TrangThaiChamCong | AttendanceStatus_ID | TTCC001 |
| ChamCongNgay | Attendance_ID | CC001 |
| ChamCongThang | MonthlyAttendance_ID | CCT001 |
| BangLuong | Payroll_ID | BL001 |
| QuyDinhPhuCap | AllowanceRule_ID | QDPC001 |
| PhuCapNhanVien | EmployeeAllowance_ID | PCNV001 |
| QuyDinhKhenThuong | RewardRule_ID | QDT001 |
| KhenThuongNhanVien | EmployeeReward_ID | KT001 |
| ThamSoHeThong | Parameter_ID | MIN_BASE_SALARY |
| QuyDinhPhat | PenaltyRule_ID | QDP001 |

SQL Server sinh mã khi thêm mới; GUI gửi Ma rỗng và nhận lại mã vừa lưu. Riêng tham số hệ thống dùng thuộc tính `Id` ánh xạ duy nhất đến `Parameter_ID`. Database cũ dùng khóa số được chuyển bằng `database/09_SingleBusinessKeys.sql` sau script 07; database đã có `Employee_ID` được script 09 bỏ qua.

## File theo từng thực thể

Mỗi thực thể có ba file xử lý chính và một model. Các đường dẫn dưới đây tính từ thư mục gốc repository:

| Thực thể/nhóm | GUI | BUS | DAO | Model trong DAO |
|---|---|---|---|---|
| Nhân sự/Nhân viên | GUI/EmployeeForm.cs | BUS/EmployeeBUS.cs | DAO/EmployeeDAO.cs | DAO/Employee.cs |
| Nhân sự/Phòng ban | GUI/DepartmentForm.cs | BUS/DepartmentBUS.cs | DAO/DepartmentDAO.cs | DAO/Department.cs |
| Nhân sự/Chức vụ | GUI/PositionForm.cs | BUS/PositionBUS.cs | DAO/PositionDAO.cs | DAO/Position.cs |
| Dự án | GUI/ProjectForm.cs | BUS/ProjectBUS.cs | DAO/ProjectDAO.cs | DAO/Project.cs |
| Chi tiết dự án | GUI/ProjectDetailForm.cs | BUS/ProjectDetailBUS.cs | DAO/ProjectDetailDAO.cs | DAO/ProjectDetail.cs |
| Công việc dự án | GUI/ProjectTaskForm.cs | BUS/ProjectTaskBUS.cs | DAO/ProjectTaskDAO.cs | DAO/ProjectTask.cs |
| Phân công | GUI/AssignmentForm.cs | BUS/AssignmentBUS.cs | DAO/AssignmentDAO.cs | DAO/Assignment.cs |
| Trạng thái chấm công | GUI/AttendanceStatusForm.cs | BUS/AttendanceStatusBUS.cs | DAO/AttendanceStatusDAO.cs | DAO/AttendanceStatusInfo.cs |
| Chấm công ngày | GUI/AttendanceForm.cs | BUS/AttendanceBUS.cs | DAO/AttendanceDAO.cs | DAO/Attendance.cs |
| Chấm công tháng | GUI/MonthlyAttendanceForm.cs | BUS/MonthlyAttendanceBUS.cs | DAO/MonthlyAttendanceDAO.cs | DAO/MonthlyAttendance.cs |
| Bảng lương | GUI/PayrollForm.cs | BUS/BangLuongBUS.cs | DAO/BangLuongDAO.cs | DAO/Payroll.cs |
| Thông tin phạt (dữ liệu từ Payroll) | GUI/PenaltyInfoForm.cs | BUS/PenaltyInfoBUS.cs | DAO/PenaltyInfoDAO.cs | DAO/PenaltyInfo.cs |
| Quy định phụ cấp | GUI/SeniorityAllowanceRuleForm.cs | BUS/SeniorityAllowanceRuleBUS.cs | DAO/SeniorityAllowanceRuleDAO.cs | DAO/SeniorityAllowanceRule.cs |
| Phụ cấp nhân viên | GUI/EmployeeAllowanceForm.cs | BUS/PhuCapNhanVienBUS.cs | DAO/PhuCapNhanVienDAO.cs | DAO/EmployeeAllowance.cs |
| Quy định thưởng | GUI/RewardRuleForm.cs | BUS/RewardRuleBUS.cs | DAO/RewardRuleDAO.cs | DAO/RewardRule.cs |
| Khen thưởng nhân viên | GUI/EmployeeRewardForm.cs | BUS/KhenThuongNhanVienBUS.cs | DAO/KhenThuongNhanVienDAO.cs | DAO/EmployeeReward.cs |
| Tham số hệ thống | GUI/SystemParameterForm.cs | BUS/SystemParameterBUS.cs | DAO/SystemParameterDAO.cs | DAO/SystemParameter.cs |

## Trách nhiệm

- GUI: các màn hình thực thể, MainForm, form tra cứu, control dùng chung và Program.cs.
- BUS: kiểm tra dữ liệu, xử lý nghiệp vụ, tìm kiếm trên ArrayList, tính công/lương, Excel/PDF và thống kê. ServiceFactory tạo các service và DAO bằng cùng cấu hình kết nối.
- DAO: các model dữ liệu, lớp truy cập SQL, interface DAO, truy vấn hỗ trợ và MyConnection.cs. Mỗi truy vấn mở và giải phóng kết nối, truyền dữ liệu đầu vào qua tham số SQL.
- Web: một trang bảng lương tại Pages/Payroll.cshtml; PayrollModel xử lý GET/POST trong Payroll.cshtml.cs và gọi cùng BangLuongBUS với WinForms. Pages/Shared chứa layout và partial, wwwroot chỉ chứa CSS/JS hỗ trợ giao diện.

Namespace chính là GUI, BUS, DAO. Web dùng các namespace Web.Pages, Web.Controllers, Web.Configuration, Web.Extensions và Web.Models.

AttendanceForm giữ hai ListView liên kết theo trạng thái. AttendanceStatusForm quản lý riêng thêm/sửa/xóa trạng thái. Các lớp nền, helper và interface vẫn là file hỗ trợ trong ba lớp.

Các nhóm HumanResources, ProjectManagement, SalaryInformation dùng để phân công nghiệp vụ và đối chiếu ERD. Danh sách file được đặt phẳng để dễ tìm. Xem [ERD](diagrams/ERD_HumanResources.drawio) và [hướng dẫn dự án](project-management.md).

bin/ và obj/ là sản phẩm build, được Git bỏ qua và ẩn trong Explorer của VS Code. Việc tổ chức lại source không thay đổi bảng, thuộc tính hoặc dữ liệu SQL Server.
