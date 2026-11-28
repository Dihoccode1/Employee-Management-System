using BUS;
using DAO;
using DAO.Common;

namespace BUS.Common;

// Khởi tạo service cho WinForms và API. Các DAO và chuỗi kết nối được nối tại đây.
public static class ServiceFactory
{
    // TƯ DUY: Nhận cấu hình và tạo service đọc, ghi phòng ban.
    public static DepartmentService CreateDepartmentService(string connection_string)
    {
        // Bước 1: Nối service với DAO dùng chuỗi kết nối đã truyền.
        return new DepartmentService(new DepartmentDao(new MyConnection(connection_string)));
    }

    // TƯ DUY: Nhận cấu hình và tạo service đọc, ghi chức vụ.
    public static PositionService CreatePositionService(string connection_string)
    {
        // Bước 1: Nối service với DAO dùng chuỗi kết nối đã truyền.
        return new PositionService(new PositionDao(new MyConnection(connection_string)));
    }

    // TƯ DUY: Nhận cấu hình và tạo service quản lý hồ sơ nhân viên.
    public static EmployeeService CreateEmployeeService(string connection_string)
    {
        // Bước 1: Dùng cùng cấu hình cho hồ sơ và tham số lương tối thiểu.
        MyConnection connection = new MyConnection(connection_string);
        return new EmployeeService(new EmployeeDao(connection), new SystemParameterDao(connection));
    }

    // TƯ DUY: Nhận cấu hình và tạo service quản lý hợp đồng.
    public static ContractService CreateContractService(string connection_string)
    {
        // Bước 1: Dùng cùng cấu hình cho hợp đồng và tham số lương tối thiểu.
        MyConnection connection = new MyConnection(connection_string);
        return new ContractService(new ContractDao(connection), new SystemParameterDao(connection));
    }

    // TƯ DUY: Nhận cấu hình và tạo service nhập, xuất danh sách nhân viên.
    public static EmployeeExcelService CreateEmployeeExcelService(string connection_string)
    {
        // Bước 1: Tạo các service dùng để kiểm tra nhân viên, phòng ban và chức vụ.
        return new EmployeeExcelService(
            CreateEmployeeService(connection_string),
            CreateDepartmentService(connection_string),
            CreatePositionService(connection_string));
    }

    // TƯ DUY: Nhận cấu hình và tạo service đọc, ghi tham số hệ thống.
    public static SystemParameterService CreateSystemParameterService(string connection_string)
    {
        // Bước 1: Nối service với DAO dùng chuỗi kết nối đã truyền.
        return new SystemParameterService(new SystemParameterDao(new MyConnection(connection_string)));
    }

    // TƯ DUY: Trả về service chấm công cho nơi gọi.
    public static AttendanceService CreateAttendanceService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho chấm công.
        return new(new AttendanceDao(new MyConnection(connection_string)));
    }

    public static AttendanceStatusService CreateAttendanceStatusService(string connection_string)
        => new(new AttendanceStatusDao(new MyConnection(connection_string)));

    // Khởi tạo BUS MonthlyAttendance và các DAO bằng MyConnection.
    public static MonthlyAttendanceService CreateMonthlyAttendanceService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new MonthlyAttendanceDao(connection_factory), new PayrollInputsDao(connection_factory));
    }

    // Khởi tạo BUS Payroll và các DAO bằng MyConnection.
    public static PayrollService CreatePayrollService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new PayrollDao(connection_factory), new MonthlyAttendanceDao(connection_factory), new PayrollInputsDao(connection_factory));
    }

    // Khởi tạo BUS SeniorityAllowanceRule và các DAO bằng MyConnection.
    public static SeniorityAllowanceRuleService CreateSeniorityAllowanceRuleService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new SeniorityAllowanceRuleDao(connection_factory));
    }

    // Khởi tạo BUS EmployeeSeniorityAllowance và các DAO bằng MyConnection.
    public static EmployeeSeniorityAllowanceService CreateEmployeeSeniorityAllowanceService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new EmployeeSeniorityAllowanceDao(connection_factory), new SeniorityAllowanceRuleDao(connection_factory), new PayrollInputsDao(connection_factory));
    }

    // Khởi tạo BUS RewardRule và các DAO bằng MyConnection.
    public static RewardRuleService CreateRewardRuleService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new RewardRuleDao(connection_factory));
    }

    // Khởi tạo BUS EmployeeReward và các DAO bằng MyConnection.
    public static EmployeeRewardService CreateEmployeeRewardService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new EmployeeRewardDao(connection_factory), new RewardRuleDao(connection_factory), new PayrollInputsDao(connection_factory));
    }

    // GUI chỉ gọi factory; việc tạo DAO được giữ trong BUS.
    // TƯ DUY: Trả về service dự án cho nơi gọi.
    public static ProjectService CreateProjectService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho dự án.
        var dao = new ProjectDao(new MyConnection(connection_string));
        return new ProjectService(dao);
    }

    // TƯ DUY: Trả về service chi tiết dự án cho nơi gọi.
    public static ProjectDetailService CreateProjectDetailService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho chi tiết dự án.
        var dao = new ProjectDetailDao(new MyConnection(connection_string));
        return new ProjectDetailService(dao);
    }

    // TƯ DUY: Trả về service công việc dự án cho nơi gọi.
    public static ProjectTaskService CreateProjectTaskService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho công việc dự án.
        var dao = new ProjectTaskDao(new MyConnection(connection_string));
        return new ProjectTaskService(dao);
    }

    // TƯ DUY: Trả về service phân công cho nơi gọi.
    public static AssignmentService CreateAssignmentService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho phân công.
        var dao = new AssignmentDao(new MyConnection(connection_string));
        return new AssignmentService(dao);
    }

    // TƯ DUY: Trả về service tra cứu dự án cho nơi gọi.
    public static ProjectLookupService CreateProjectLookupService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho tra cứu dự án.
        var dao = new ProjectLookupDao(new MyConnection(connection_string));
        return new ProjectLookupService(dao);
    }

    // TƯ DUY: Trả về service thống kê dự án cho nơi gọi.
    public static ProjectStatisticsService CreateProjectStatisticsService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho thống kê dự án.
        var dao = new ProjectStatisticsDao(new MyConnection(connection_string));
        return new ProjectStatisticsService(dao);
    }

    // TƯ DUY: Trả về service xuất báo cáo PDF cho nơi gọi.
    public static ProjectPdfReportService CreateProjectPdfReportService()
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho xuất báo cáo PDF.
        return new();
    }
}
