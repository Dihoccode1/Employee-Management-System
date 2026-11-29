# Kiến trúc

Ứng dụng dùng ba project GUI, BUS, DAO và một project Web dùng chung BUS/DAO. File đặt trực tiếp trong từng lớp theo cách tổ chức của Pharma-Pos. Model nằm trong DAO; các file hỗ trợ nằm trực tiếp trong project sử dụng chúng.

Luồng WinForms: GUI → BUS → DAO → MyConnection → SQL Server.

Luồng web: trình duyệt → ASP.NET Core Web API → BUS → DAO → MyConnection → SQL Server.

ProjectReference: GUI → BUS, Web → BUS, BUS → DAO. DAO dùng Microsoft.Data.SqlClient; model trong DAO không chứa giao diện. GUI và Web trao đổi model qua các service BUS, không viết SQL trong form hoặc controller.

## File theo từng thực thể

Mỗi thực thể có ba file xử lý chính và một model. Các đường dẫn dưới đây tính từ thư mục gốc repository:

| Thực thể/nhóm | GUI | BUS | DAO | Model trong DAO |
|---|---|---|---|---|
| HumanResources/Employees | GUI/EmployeeForm.cs | BUS/EmployeeService.cs | DAO/EmployeeDao.cs | DAO/Employee.cs |
| HumanResources/Departments | GUI/DepartmentForm.cs | BUS/DepartmentService.cs | DAO/DepartmentDao.cs | DAO/Department.cs |
| HumanResources/Positions | GUI/PositionForm.cs | BUS/PositionService.cs | DAO/PositionDao.cs | DAO/Position.cs |
| HumanResources/Contracts | GUI/ContractForm.cs | BUS/ContractService.cs | DAO/ContractDao.cs | DAO/Contract.cs |
| ProjectManagement/Projects | GUI/ProjectForm.cs | BUS/ProjectService.cs | DAO/ProjectDao.cs | DAO/Project.cs |
| ProjectManagement/ProjectDetails | GUI/ProjectDetailForm.cs | BUS/ProjectDetailService.cs | DAO/ProjectDetailDao.cs | DAO/ProjectDetail.cs |
| ProjectManagement/Tasks | GUI/ProjectTaskForm.cs | BUS/ProjectTaskService.cs | DAO/ProjectTaskDao.cs | DAO/ProjectTask.cs |
| ProjectManagement/Assignments | GUI/AssignmentForm.cs | BUS/AssignmentService.cs | DAO/AssignmentDao.cs | DAO/Assignment.cs |
| SalaryInformation/AttendanceStatuses | GUI/AttendanceStatusForm.cs | BUS/AttendanceStatusService.cs | DAO/AttendanceStatusDao.cs | DAO/AttendanceStatusInfo.cs |
| SalaryInformation/Attendance | GUI/AttendanceForm.cs | BUS/AttendanceService.cs | DAO/AttendanceDao.cs | DAO/Attendance.cs |
| SalaryInformation/MonthlyAttendance | GUI/MonthlyAttendanceForm.cs | BUS/MonthlyAttendanceService.cs | DAO/MonthlyAttendanceDao.cs | DAO/MonthlyAttendance.cs |
| SalaryInformation/Payroll | GUI/PayrollForm.cs | BUS/PayrollService.cs | DAO/PayrollDao.cs | DAO/Payroll.cs |
| SalaryInformation/SeniorityAllowanceRules | GUI/SeniorityAllowanceRuleForm.cs | BUS/SeniorityAllowanceRuleService.cs | DAO/SeniorityAllowanceRuleDao.cs | DAO/SeniorityAllowanceRule.cs |
| SalaryInformation/EmployeeSeniorityAllowances | GUI/EmployeeSeniorityAllowanceForm.cs | BUS/EmployeeSeniorityAllowanceService.cs | DAO/EmployeeSeniorityAllowanceDao.cs | DAO/EmployeeSeniorityAllowance.cs |
| SalaryInformation/RewardRules | GUI/RewardRuleForm.cs | BUS/RewardRuleService.cs | DAO/RewardRuleDao.cs | DAO/RewardRule.cs |
| SalaryInformation/EmployeeRewards | GUI/EmployeeRewardForm.cs | BUS/EmployeeRewardService.cs | DAO/EmployeeRewardDao.cs | DAO/EmployeeReward.cs |
| Settings | GUI/SystemParameterForm.cs | BUS/SystemParameterService.cs | DAO/SystemParameterDao.cs | DAO/SystemParameter.cs |

## Trách nhiệm

- GUI: các form thực thể, MainForm, form tra cứu, control dùng chung và Program.cs.
- BUS: kiểm tra dữ liệu, xử lý nghiệp vụ, tìm kiếm trên ArrayList, tính công/lương, Excel/PDF và thống kê. ServiceFactory tạo các service và DAO bằng cùng cấu hình kết nối.
- DAO: các model dữ liệu, lớp truy cập SQL, interface DAO, truy vấn hỗ trợ và MyConnection.cs. Mỗi truy vấn mở và giải phóng kết nối, truyền dữ liệu đầu vào qua tham số SQL.
- Web: một trang bảng lương tại wwwroot/index.html; PayrollController gọi cùng PayrollService với WinForms.

Namespace chính là GUI, BUS, DAO. Web dùng các namespace Web.Controllers, Web.Configuration, Web.Extensions và Web.Models.

AttendanceForm giữ hai ListView liên kết theo trạng thái. AttendanceStatusForm quản lý riêng thêm/sửa/xóa trạng thái. Các lớp nền, helper và interface vẫn là file hỗ trợ trong ba lớp.

Các nhóm HumanResources, ProjectManagement, SalaryInformation dùng để phân công nghiệp vụ và đối chiếu ERD. Danh sách file được đặt phẳng để dễ tìm. Xem [ERD](diagrams/ERD_QLNS.drawio) và [hướng dẫn dự án](project-management.md).

bin/ và obj/ là sản phẩm build, được Git bỏ qua và ẩn trong Explorer của VS Code. Việc tổ chức lại source không thay đổi bảng, thuộc tính hoặc dữ liệu SQL Server.
