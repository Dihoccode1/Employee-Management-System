# Kiến trúc

Luồng xử lý: GUI → BUS → DAO → MyConnection → SQL Server. DTO dùng chung để trao đổi dữ liệu, không phải lớp xử lý thứ tư.

## Ba file chính cho mỗi thực thể

Mỗi thực thể có GUI (`Form.cs`), BUS (`Service.cs`) và DAO (`Dao.cs`) riêng. GUI nhận thao tác và hiển thị dữ liệu; BUS kiểm tra và xử lý nghiệp vụ; DAO chạy SQL có tham số, tạo kết nối qua `DAO/Common/MyConnection.cs`. `BUS/Common/ServiceFactory.cs` khởi tạo các dependency, giữ GUI không gọi DAO trực tiếp.

Mở trực tiếp `src/GUI`, `src/BUS` hoặc `src/DAO` sẽ thấy 17 file thực thể của lớp đó. Các đường dẫn trong bảng tính từ `src/`; cột đầu chỉ nhóm nghiệp vụ để đối chiếu ERD:

| Nhóm/thực thể | GUI | BUS | DAO |
|---|---|---|---|
| HumanResources/Employees | GUI/EmployeeForm.cs | BUS/EmployeeService.cs | DAO/EmployeeDao.cs |
| HumanResources/Departments | GUI/DepartmentForm.cs | BUS/DepartmentService.cs | DAO/DepartmentDao.cs |
| HumanResources/Positions | GUI/PositionForm.cs | BUS/PositionService.cs | DAO/PositionDao.cs |
| HumanResources/Contracts | GUI/ContractForm.cs | BUS/ContractService.cs | DAO/ContractDao.cs |
| ProjectManagement/Projects | GUI/ProjectForm.cs | BUS/ProjectService.cs | DAO/ProjectDao.cs |
| ProjectManagement/ProjectDetails | GUI/ProjectDetailForm.cs | BUS/ProjectDetailService.cs | DAO/ProjectDetailDao.cs |
| ProjectManagement/Tasks | GUI/ProjectTaskForm.cs | BUS/ProjectTaskService.cs | DAO/ProjectTaskDao.cs |
| ProjectManagement/Assignments | GUI/AssignmentForm.cs | BUS/AssignmentService.cs | DAO/AssignmentDao.cs |
| SalaryInformation/AttendanceStatuses | GUI/AttendanceStatusForm.cs | BUS/AttendanceStatusService.cs | DAO/AttendanceStatusDao.cs |
| SalaryInformation/Attendance | GUI/AttendanceForm.cs | BUS/AttendanceService.cs | DAO/AttendanceDao.cs |
| SalaryInformation/MonthlyAttendance | GUI/MonthlyAttendanceForm.cs | BUS/MonthlyAttendanceService.cs | DAO/MonthlyAttendanceDao.cs |
| SalaryInformation/Payroll | GUI/PayrollForm.cs | BUS/PayrollService.cs | DAO/PayrollDao.cs |
| SalaryInformation/SeniorityAllowanceRules | GUI/SeniorityAllowanceRuleForm.cs | BUS/SeniorityAllowanceRuleService.cs | DAO/SeniorityAllowanceRuleDao.cs |
| SalaryInformation/EmployeeSeniorityAllowances | GUI/EmployeeSeniorityAllowanceForm.cs | BUS/EmployeeSeniorityAllowanceService.cs | DAO/EmployeeSeniorityAllowanceDao.cs |
| SalaryInformation/RewardRules | GUI/RewardRuleForm.cs | BUS/RewardRuleService.cs | DAO/RewardRuleDao.cs |
| SalaryInformation/EmployeeRewards | GUI/EmployeeRewardForm.cs | BUS/EmployeeRewardService.cs | DAO/EmployeeRewardDao.cs |
| Settings | GUI/SystemParameterForm.cs | BUS/SystemParameterService.cs | DAO/SystemParameterDao.cs |

DTO, interface DAO, form nền, form tra cứu và helper dùng chung vẫn được giữ. Ba file là ba file xử lý chính của từng thực thể. `SalarySearch` và `SalaryValidation` dùng chung tìm kiếm/kiểm tra dữ liệu; `PayrollInputsDao` đọc dữ liệu liên quan phục vụ tổng hợp công và tính lương. Không còn service tổng gộp CRUD của các thực thể lương.

`AttendanceForm` giữ hai `ListView` liên kết theo trạng thái. Thêm/sửa/xóa trạng thái nằm trong `AttendanceStatusForm`, mở từ menu Thông tin lương hoặc nút Quản lý trạng thái. Web dùng chung `PayrollService` với WinForms.

Phần web có luồng: trình duyệt (HTML/CSS/JavaScript) → ASP.NET Core Web API → BUS → DAO → SQL Server. API là điểm vào HTTP của lớp giao diện, dùng chung BUS/DAO/DTO với WinForms. Các file giao diện web được phục vụ từ `API/wwwroot`.

Tham chiếu project: GUI → BUS, DTO; BUS → DAO, DTO; DAO → DTO. ServiceFactory khởi tạo các dependency, giữ GUI không tham chiếu trực tiếp DAO.

API → BUS, DTO; API không tham chiếu GUI hoặc DAO. `API/Extensions/ServiceCollectionExtensions.cs` đăng ký service bằng `ServiceFactory` của BUS. Chi tiết: [Web API](web-api.md).

Các service nhân sự gọi trực tiếp DAO để đọc và ghi dữ liệu. Các service quản lý dự án nhận interface DAO vì bộ kiểm thử dùng cả DAO thật và DAO giả lập.

## Nhóm nghiệp vụ theo màu ERD

Các file thực thể của GUI, BUS và DAO đặt trực tiếp ở thư mục gốc, dùng namespace `GUI`, `BUS`, `DAO`. DTO và phần khung API vẫn chia nhóm nghiệp vụ theo màu ERD. Mỗi lớp có một thư mục `Common/` chứa các file hỗ trợ, dùng namespace `GUI.Common`, `BUS.Common`, `DAO.Common`.

| Màu | Nhóm | Thư mục con | Bảng/chức năng |
|---|---|---|---|
| Xanh lá | HumanResources | Departments | Phòng ban |
| Xanh lá | HumanResources | Positions | Chức vụ |
| Xanh lá | HumanResources | Employees | Nhân viên |
| Xanh lá | HumanResources | Contracts | Hợp đồng lao động |
| Đỏ | ProjectManagement | Projects | Dự án |
| Đỏ | ProjectManagement | ProjectDetails | Chi tiết dự án |
| Đỏ | ProjectManagement | Tasks | Công việc |
| Đỏ | ProjectManagement | Assignments | Phân công |
| Xanh lam | SalaryInformation | MonthlyAttendance | Thông tin chấm công tháng |
| Xanh lam | SalaryInformation | Attendance | Bảng chấm công |
| Xanh lam | SalaryInformation | AttendanceStatuses | Bảng trạng thái chấm công |
| Xanh lam | SalaryInformation | Payroll | Bảng lương |
| Xanh lam | SalaryInformation | SeniorityAllowanceRules | Quy định phụ cấp thâm niên |
| Xanh lam | SalaryInformation | EmployeeSeniorityAllowances | Nhân viên phụ cấp thâm niên |
| Xanh lam | SalaryInformation | EmployeeRewards | Nhân viên khen thưởng |
| Xanh lam | SalaryInformation | RewardRules | Quy định thưởng chung |

Các phần dùng chung (kết nối, thống kê, tham số, tra cứu, Excel/PDF) nằm ngoài ba nhóm. Đây là cách tổ chức module trong kiến trúc 3 lớp, không tạo thêm project hoặc lớp kiến trúc.

ERD gốc: [Sơ đồ quản lý nhân sự](diagrams/ERD_quan_ly_nhan_su_chu_lon.drawio). ProjectManagement đã triển khai với quan hệ Projects → ProjectDetails → ProjectTasks → Assignments. Mỗi bảng con giữ khóa ngoại đến bảng cha; không có khóa ngoại ngược. Các khác biệt với ERD và quy tắc nhập tay được giải thích trong [ProjectManagement](project-management.md). Các module còn lại chưa đồng bộ đầy đủ với ERD.

## Các phần hỗ trợ

| Thư mục | Nội dung |
|---|---|
| `GUI/Common/` | MainForm, Program, form nền, form tra cứu, menu, controls, lưu lựa chọn, xem báo cáo và thống kê |
| `BUS/Common/` | ServiceFactory, kiểm tra dữ liệu, tìm kiếm, tra cứu, nhập/xuất Excel, xuất PDF và thống kê |
| `DAO/Common/` | MyConnection, helper SQL, interface DAO, truy vấn tra cứu, thống kê và dữ liệu đầu vào tính lương |

17 file thực thể của mỗi lớp nằm trực tiếp ở thư mục gốc. File hỗ trợ nằm trực tiếp trong `Common/`, không chia tiếp thành nhiều thư mục nhỏ. `MyConnection` vẫn tạo kết nối SQL Server cho DAO; mỗi truy vấn tự mở và giải phóng kết nối.

`bin/` và `obj/` là sản phẩm build của .NET, được Git bỏ qua và được ẩn trong Explorer của VS Code qua `.vscode/settings.json`.

## Quy ước theo môn học

- Tên lớp truy cập dữ liệu là DAO; các class repository hiện tại thuộc DAO, không tạo thêm một project DAL song song.
- `DAO/Common/MyConnection.cs` tạo kết nối SQL Server, được truyền vào repository qua constructor. Mỗi truy vấn tự mở và giải phóng kết nối.
- ProjectManagement tìm kiếm trên `ArrayList` trong BUS; GUI giữ danh sách đã tải, BUS trả kết quả theo mã/tên/trạng thái và các trường liên quan. Nhân viên vẫn chỉ đọc danh sách bằng `IReadOnlyList<EmployeeDto>`.
- Form main–sub dùng hai `ListView` cho quan hệ một–nhiều, chẳng hạn chọn nhân viên để hiện danh sách hợp đồng. `MainForm` hiện chưa có bố cục menu trái/form con hoặc phần main–sub này.

ProjectManagement kiểm tra dữ liệu trong BUS; DAO dùng tham số SQL và mỗi thao tác ghi một bảng. SQL Server chặn xóa khi còn dữ liệu con bằng khóa ngoại không cascade. Script 03 bổ sung bảng vào database cũ; không cần xóa dữ liệu nhân sự. Các module chưa triển khai vẫn cần bổ sung validation, transaction nếu ghi nhiều bảng và migration khi thay đổi schema. Nếu đề tài cần đăng nhập, thiết kế thêm xác thực và phân quyền.
