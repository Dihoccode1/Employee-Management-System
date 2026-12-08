using DAO;

namespace BUS;

// Khởi tạo dịch vụ cho WinForms và API. Các DAO và chuỗi kết nối được nối tại đây.
public static class ServiceFactory
{
    // TƯ DUY: Nhận cấu hình và tạo dịch vụ đọc, ghi phòng ban.
    public static DepartmentBUS CreateDepartmentService(string connection_string)
    {
        // Bước 1: Nối dịch vụ với DAO dùng chuỗi kết nối đã truyền.
        return new DepartmentBUS(new DepartmentDAO(new MyConnection(connection_string)));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ đọc, ghi chức vụ.
    public static PositionBUS CreatePositionService(string connection_string)
    {
        // Bước 1: Nối dịch vụ với DAO dùng chuỗi kết nối đã truyền.
        return new PositionBUS(new PositionDAO(new MyConnection(connection_string)));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ quản lý hồ sơ nhân viên.
    public static EmployeeBUS CreateEmployeeService(string connection_string)
    {
        // Bước 1: Dùng cùng cấu hình cho hồ sơ và tham số lương tối thiểu.
        MyConnection connection = new MyConnection(connection_string);
        return new EmployeeBUS(new EmployeeDAO(connection), new SystemParameterDAO(connection));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ nhập, xuất danh sách nhân viên.
    public static EmployeeExcelBUS CreateEmployeeExcelService(string connection_string)
    {
        // Bước 1: Tạo các dịch vụ dùng để kiểm tra nhân viên, phòng ban và chức vụ.
        return new EmployeeExcelBUS(
            CreateEmployeeService(connection_string),
            CreateDepartmentService(connection_string),
            CreatePositionService(connection_string));
    }

    // TƯ DUY: Nhận cấu hình và tạo dịch vụ đọc, ghi tham số hệ thống.
    public static SystemParameterBUS CreateSystemParameterService(string connection_string)
    {
        // Bước 1: Nối dịch vụ với DAO dùng chuỗi kết nối đã truyền.
        return new SystemParameterBUS(new SystemParameterDAO(new MyConnection(connection_string)));
    }

    // TƯ DUY: Trả về dịch vụ chấm công cho nơi gọi.
    public static AttendanceBUS CreateAttendanceService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho chấm công.
        return new(new AttendanceDAO(new MyConnection(connection_string)));
    }

    public static AttendanceStatusBUS CreateAttendanceStatusService(string connection_string)
        => new(new AttendanceStatusDAO(new MyConnection(connection_string)));

    // Khởi tạo BUS ChamCongThang và các DAO bằng MyConnection.
    public static MonthlyAttendanceBUS CreateMonthlyAttendanceService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new MonthlyAttendanceDAO(connection_factory), new PayrollInputsDAO(connection_factory),
            new SystemParameterDAO(connection_factory));
    }

    // Khởi tạo BUS BangLuong và các DAO bằng MyConnection.
    public static BangLuongBUS CreatePayrollService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new BangLuongDAO(connection_factory), new MonthlyAttendanceDAO(connection_factory), new PayrollInputsDAO(connection_factory));
    }

    public static PenaltyRuleBUS CreatePenaltyRuleService(string connection_string) =>
        new(new PenaltyRuleDAO(new MyConnection(connection_string)));

    public static PenaltyInfoBUS CreatePenaltyInfoService(string connection_string)
    {
        var connection = new MyConnection(connection_string);
        return new(new PenaltyInfoDAO(connection), new PenaltyRuleDAO(connection));
    }

    // Khởi tạo BUS QuyDinhPhuCapThamNien và các DAO bằng MyConnection.
    public static SeniorityAllowanceRuleBUS CreateSeniorityAllowanceRuleService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new SeniorityAllowanceRuleDAO(connection_factory));
    }

    // Khởi tạo BUS PhuCapNhanVien và các DAO bằng MyConnection.
    public static PhuCapNhanVienBUS CreateEmployeeSeniorityAllowanceService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new PhuCapNhanVienDAO(connection_factory), new SeniorityAllowanceRuleDAO(connection_factory), new PayrollInputsDAO(connection_factory));
    }

    // Khởi tạo BUS QuyDinhThuong và các DAO bằng MyConnection.
    public static RewardRuleBUS CreateRewardRuleService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new RewardRuleDAO(connection_factory));
    }

    // Khởi tạo BUS KhenThuongNhanVien và các DAO bằng MyConnection.
    public static KhenThuongNhanVienBUS CreateEmployeeRewardService(string connection_string)
    {
        var connection_factory = new MyConnection(connection_string);
        return new(new KhenThuongNhanVienDAO(connection_factory), new RewardRuleDAO(connection_factory), new PayrollInputsDAO(connection_factory));
    }

    // GUI chỉ gọi factory; việc tạo DAO được giữ trong BUS.
    // TƯ DUY: Trả về dịch vụ dự án cho nơi gọi.
    public static ProjectBUS CreateProjectService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho dự án.
        var dao = new ProjectDAO(new MyConnection(connection_string));
        return new ProjectBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ chi tiết dự án cho nơi gọi.
    public static ProjectDetailBUS CreateProjectDetailService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho chi tiết dự án.
        var dao = new ProjectDetailDAO(new MyConnection(connection_string));
        return new ProjectDetailBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ công việc dự án cho nơi gọi.
    public static ProjectTaskBUS CreateProjectTaskService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho công việc dự án.
        var dao = new ProjectTaskDAO(new MyConnection(connection_string));
        return new ProjectTaskBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ phân công cho nơi gọi.
    public static AssignmentBUS CreateAssignmentService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho phân công.
        var dao = new AssignmentDAO(new MyConnection(connection_string));
        return new AssignmentBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ tra cứu dự án cho nơi gọi.
    public static ProjectLookupBUS CreateProjectLookupService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho tra cứu dự án.
        var dao = new ProjectLookupDAO(new MyConnection(connection_string));
        return new ProjectLookupBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ thống kê dự án cho nơi gọi.
    public static ProjectStatisticsBUS CreateProjectStatisticsService(string connection_string)
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho thống kê dự án.
        var dao = new ProjectStatisticsDAO(new MyConnection(connection_string));
        return new ProjectStatisticsBUS(dao);
    }

    // TƯ DUY: Trả về dịch vụ xuất báo cáo PDF cho nơi gọi.
    public static ProjectPdfReportBUS CreateProjectPdfReportService()
    {
        // Bước 1: Khởi tạo đối tượng và gắn phụ thuộc cần thiết cho xuất báo cáo PDF.
        return new();
    }

    public static ProjectStatisticsExcelBUS CreateProjectStatisticsExcelService() => new();

    public static StatisticsBUS CreateStatisticsService(string connection_string) =>
        new(new StatisticsDAO(new MyConnection(connection_string)), CreateProjectStatisticsService(connection_string));
}
