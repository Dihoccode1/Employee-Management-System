using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

// Kiểm tra demo: các lệnh ghi chỉ được gọi từ KiemThuTichHopSQL với co_so_du_lieu GUID riêng.
internal static class DemoReadinessCases
{
    private static string OutputDirectory => Path.Combine(AppContext.BaseDirectory, "DemoAuditFiles");

    public static async Task VerifySqlAsync(string connection_string)
    {
        Directory.CreateDirectory(OutputDirectory);
        var employees = ServiceFactory.CreateEmployeeService(connection_string);
        var departments = ServiceFactory.CreateDepartmentService(connection_string);
        var positions = ServiceFactory.CreatePositionService(connection_string);
        var parameters = ServiceFactory.CreateSystemParameterService(connection_string);
        string department_id = await departments.AddAsync(new Department { Name = "Phòng kiểm tra demo", Description = "Tiếng Việt" });
        var department = (await departments.GetAllAsync()).Single(item => item.Id == department_id);
        department.Description = "Đã cập nhật";
        await departments.UpdateAsync(department);
        Program.Assert((await departments.GetAllAsync()).Single(item => item.Id == department_id).Description == "Đã cập nhật", "Department update persists.");
        string position_id = await positions.AddAsync(new Position { Name = "Vị trí demo", AllowanceAmount = 500000.25m });
        var emp = new Employee
        {
            LastName = "Kiểm thử",
            FirstName = "Demo",
            DateOfBirth = new(1990, 1, 1),
            HireDate = new(2026, 1, 1),
            PhoneNumber = "0909876543",
            Email = "audit@gmail.com",
            DepartmentId = department_id,
            PositionId = position_id,
            CurrentBaseSalary = 7800000,
            Gender = "Nam",
            Status = "Đang làm việc",
            IsActive = true,
            Degree = "Đại học"
        };
        string employee_id = await employees.AddAsync(emp);
        emp.PhoneNumber = "0901234567";
        await employees.UpdateAsync(emp);
        var saved_employee = (await employees.GetAllAsync()).Single(item => item.Id == employee_id);
        Program.Assert(saved_employee.PhoneNumber == "0901234567" && saved_employee.DepartmentName == department.Name
            && saved_employee.PositionName == "Vị trí demo" && saved_employee.Email == "audit@gmail.com", "Employee update and joined display names persist.");
        await Program.Reject<InvalidOperationException>(() => departments.DeleteAsync(department_id));
        await Program.Reject<InvalidOperationException>(() => positions.DeleteAsync(position_id));
        var args = new SystemParameter { Id = "DEMO_AUDIT", Name = "Tham số demo", Value = "1.25", MinValue = 0, MaxValue = 10 };
        await parameters.AddAsync(args);
        args.Value = "2.50";
        await parameters.UpdateAsync(args);
        Program.Assert(await parameters.GetDecimalValueAsync(args.Id, -1) == 2.50m, "Parameter add/update/read use database.");
        args.Value = "11";
        await Program.Reject<ArgumentException>(() => parameters.UpdateAsync(args));
        await parameters.DeleteAsync(args.Id);
        Program.Assert(await parameters.GetByCodeAsync(args.Id) is null, "Parameter delete persists.");
        Console.WriteLine("PASS DEMO: employee, department, position and business parameter CRUD/FKs");

        var statuses = ServiceFactory.CreateAttendanceStatusService(connection_string);
        string custom_status = await statuses.SaveAsync(new AttendanceStatusInfo { AttendanceStatus = "Trạng thái kiểm tra", Description = "Ban đầu" });
        await statuses.SaveAsync(new AttendanceStatusInfo { Id = custom_status, AttendanceStatus = "Trạng thái kiểm tra", Description = "Đã sửa" });
        Program.Assert((await statuses.GetAllAsync()).Single(item => item.Id == custom_status).Description == "Đã sửa", "Status update persists.");
        await statuses.DeleteAsync(custom_status);
        var status_records = await statuses.GetAllAsync();
        string present_id = status_records.FirstOrDefault(item => item.AttendanceStatus.Equals("Có mặt", StringComparison.OrdinalIgnoreCase)
            || item.AttendanceStatus.Equals("Đi làm", StringComparison.OrdinalIgnoreCase))?.Id
            ?? await statuses.SaveAsync(new AttendanceStatusInfo { AttendanceStatus = "Có mặt" });
        string paid_id = status_records.FirstOrDefault(item => item.AttendanceStatus.Equals("Nghỉ hưởng lương", StringComparison.OrdinalIgnoreCase))?.Id
            ?? await statuses.SaveAsync(new AttendanceStatusInfo { AttendanceStatus = "Nghỉ hưởng lương" });
        var attendance = ServiceFactory.CreateAttendanceService(connection_string);
        string day_id = await attendance.SaveAsync(new Attendance
        {
            EmployeeId = employee_id,
            AttendanceStatusId = present_id,
            WorkDate = new(2026, 11, 1),
            CheckIn = new(8, 0, 0),
            CheckOut = new(16, 0, 0)
        });
        await attendance.SaveAsync(new Attendance
        {
            Id = day_id,
            EmployeeId = employee_id,
            AttendanceStatusId = present_id,
            WorkDate = new(2026, 11, 1),
            CheckIn = new(8, 0, 0),
            CheckOut = new(17, 0, 0)
        });
        string paid_day_id = await attendance.SaveAsync(new Attendance
        {
            EmployeeId = employee_id,
            AttendanceStatusId = paid_id,
            WorkDate = new(2026, 11, 2),
            CheckIn = TimeSpan.Zero,
            CheckOut = TimeSpan.Zero
        });
        Program.Assert((await attendance.GetAllAsync()).Single(item => item.Id == day_id).CheckOut == new TimeSpan(17, 0, 0), "Daily attendance update persists.");
        var monthly = ServiceFactory.CreateMonthlyAttendanceService(connection_string);
        MonthlyAttendance calculated = await monthly.CalculateAsync(employee_id, 11, 2026, 26);
        Program.Assert(calculated.ActualWorkDays == 1 && calculated.PaidLeaveDays == 1 && calculated.PayrollWorkDays == 2
            && calculated.OvertimeHours == 1 && calculated.ApprovedLeaveDays == 1, "Monthly calculation includes paid leave and exact overtime.");
        var standard_hours = (await parameters.GetByCodeAsync("STANDARD_WORK_HOURS"))!;
        string original_hours = standard_hours.Value;
        standard_hours.Value = "7";
        await parameters.UpdateAsync(standard_hours);
        Program.Assert((await monthly.CalculateAsync(employee_id, 11, 2026, 26)).OvertimeHours == 2,
            "Monthly calculation uses the configured standard daily hours from SQL Server.");
        standard_hours.Value = original_hours;
        await parameters.UpdateAsync(standard_hours);
        string monthly_id = await monthly.SaveAsync("", employee_id, 11, 2026, 26);
        await monthly.SaveAsync(monthly_id, employee_id, 11, 2026, 25);
        Program.Assert((await monthly.GetAllAsync()).Single(item => item.Id == monthly_id).StandardWorkDays == 25, "Monthly update persists.");
        await monthly.SaveAsync(monthly_id, employee_id, 11, 2026, 26);
        await Program.Reject<InvalidOperationException>(() => monthly.SaveAsync("", employee_id, 11, 2026, 26));
        Console.WriteLine("PASS DEMO: daily/status CRUD and monthly calculation, add/update, duplicate period rejection");

        var allowance_rules = ServiceFactory.CreateSeniorityAllowanceRuleService(connection_string);
        var reward_rules = ServiceFactory.CreateRewardRuleService(connection_string);
        string allowance_rule_id = await allowance_rules.SaveAsync(new SeniorityAllowanceRule { Name = "Phụ cấp demo", MinimumWorkDays = 1, AllowanceAmount = 100000 });
        var allowance_rule = (await allowance_rules.GetAllAsync()).Single(item => item.Id == allowance_rule_id);
        await allowance_rules.SaveAsync(allowance_rule with { AllowanceAmount = 100000.25m, Description = "Đã cập nhật" });
        Program.Assert((await allowance_rules.GetAllAsync()).Single(item => item.Id == allowance_rule_id).AllowanceAmount == 100000.25m, "Allowance rule update persists.");
        string reward_rule_id = await reward_rules.SaveAsync(new RewardRule { Name = "Thưởng demo", MinimumWorkDays = 1, RewardAmount = 500000, EffectiveDate = new(2026, 1, 1) });
        var reward_rule = (await reward_rules.GetAllAsync()).Single(item => item.Id == reward_rule_id);
        await reward_rules.SaveAsync(reward_rule with { RewardAmount = 500000.75m, Description = "Đã cập nhật" });
        Program.Assert((await reward_rules.GetAllAsync()).Single(item => item.Id == reward_rule_id).RewardAmount == 500000.75m, "Reward rule update persists.");
        PhuCapNhanVienBUS allowances = ServiceFactory.CreateEmployeeSeniorityAllowanceService(connection_string);
        KhenThuongNhanVienBUS rewards = ServiceFactory.CreateEmployeeRewardService(connection_string);
        string allowance_id = await allowances.ThemAsync(new EmployeeAllowance
        {
            EmployeeId = employee_id,
            AllowanceRuleId = allowance_rule_id,
            AllowanceAmount = 100000.25m,
            StartDate = new(2026, 11, 1),
            EndDate = new(2026, 11, 30),
            Reason = "Ban đầu",
            PaymentStatus = "Chờ chi trả"
        });
        Program.Assert(allowances.KiemTraTrungMa(allowance_id), "Allowance add updates the BUS ArrayList after SQL succeeds.");
        allowances.DocDanhSach();
        Program.Assert(allowances.DanhSach.Cast<EmployeeAllowance>().Any(item => item.Id == allowance_id),
            "Đọc phụ cấp theo mẫu nạp đủ dữ liệu SQL vào ArrayList.");
        var allowance_item = (await allowances.LayDanhSachAsync()).Single(item => item.Id == allowance_id);
        await allowances.SuaAsync(allowance_item with { AllowanceAmount = 120000.50m, Reason = "Đã sửa" });
        Program.Assert((await allowances.LayDanhSachAsync()).Single(item => item.Id == allowance_id).Reason == "Đã sửa", "Employee allowance update persists.");
        int allowance_count = (await allowances.LayDanhSachAsync()).Count;
        await Program.Reject<ArgumentException>(() => allowances.ThemAsync(allowance_item));
        await Program.Reject<ArgumentException>(() => allowances.SuaAsync(allowance_item with { Id = "" }));
        await Program.Reject<InvalidOperationException>(() => allowances.SuaAsync(allowance_item with { Id = "PCNV_KHONG_TON_TAI" }));
        Program.Assert(!allowances.KiemTraTrungMa("PCNV_KHONG_TON_TAI"), "Failed allowance edit does not add a phantom cached record.");
        Program.Assert((await allowances.LayDanhSachAsync()).Count == allowance_count,
            "Allowance add rejects existing IDs; edit rejects empty/missing IDs without inserting.");
        string reward_id = await rewards.ThemAsync(new EmployeeReward
        {
            EmployeeId = employee_id,
            RewardRuleId = reward_rule_id,
            RewardAmount = 500000.75m,
            RewardDate = new(2026, 11, 1),
            Reason = "Ban đầu",
            PaymentStatus = "Chờ chi trả"
        });
        Program.Assert(rewards.KiemTraTrungMa(reward_id), "Reward add updates the BUS ArrayList after SQL succeeds.");
        rewards.DocDanhSach();
        Program.Assert(rewards.DanhSach.Cast<EmployeeReward>().Any(item => item.Id == reward_id),
            "Đọc khen thưởng theo mẫu nạp đủ dữ liệu SQL vào ArrayList.");
        var reward = (await rewards.LayDanhSachAsync()).Single(item => item.Id == reward_id);
        await rewards.SuaAsync(reward with { RewardAmount = 520000.25m, Reason = "Đã sửa" });
        Program.Assert((await rewards.LayDanhSachAsync()).Single(item => item.Id == reward_id).Reason == "Đã sửa", "Employee reward update persists.");
        int reward_count = (await rewards.LayDanhSachAsync()).Count;
        await Program.Reject<ArgumentException>(() => rewards.ThemAsync(reward));
        await Program.Reject<ArgumentException>(() => rewards.SuaAsync(reward with { Id = "" }));
        await Program.Reject<InvalidOperationException>(() => rewards.SuaAsync(reward with { Id = "KT_KHONG_TON_TAI" }));
        Program.Assert(!rewards.KiemTraTrungMa("KT_KHONG_TON_TAI"), "Failed reward edit does not add a phantom cached record.");
        Program.Assert((await rewards.LayDanhSachAsync()).Count == reward_count,
            "Reward add rejects existing IDs; edit rejects empty/missing IDs without inserting.");
        BangLuongBUS payrolls = ServiceFactory.CreatePayrollService(connection_string);
        Payroll payroll = await payrolls.TinhLuongAsync(monthly_id, 200000.50m, 100000.25m, "Chờ chi trả");
        Program.Assert(payroll.BaseSalary == 7800000 && payroll.SeniorityAllowance == 120000.50m && payroll.HolidayBonus == 520000.25m
            && payroll.NetSalary == 1340001.00m, "Net salary agrees with independently calculated days, rewards, allowances and penalty.");
        string payroll_id = await payrolls.ThemAsync(monthly_id, 200000.50m, 100000.25m, "Chờ chi trả",
            "Đi muộn theo biên bản kiểm thử", "Phụ cấp kiêm nhiệm");
        var payroll_with_saved_source = (await payrolls.LayDanhSachAsync()).Single(item => item.Id == payroll_id);
        Program.Assert(payroll_with_saved_source.SourceDetails is not null && payroll_with_saved_source.PenaltyReason == "Đi muộn theo biên bản kiểm thử"
            && payroll_with_saved_source.PositionAllowanceReason == "Phụ cấp kiêm nhiệm", "Lý do và nguồn tính lương lưu/đọc lại đầy đủ từ SQL.");
        await rewards.SuaAsync(reward with { RewardAmount = 620000.25m });
        var historical_source = await payrolls.LayGiaiThichAsync(payroll_with_saved_source, nameof(Payroll.HolidayBonus));
        var current_source = await payrolls.LayGiaiThichAsync(payroll_with_saved_source with { SourceDetails = null }, nameof(Payroll.HolidayBonus));
        Program.Assert(historical_source.HasSavedSource && historical_source.SourceTotal == 520000.25m
            && !current_source.HasSavedSource && current_source.SourceTotal == 620000.25m
            && current_source.SourceNote.Contains("khác số đã lưu"),
            "Sửa chứng từ không đổi nguồn lịch sử; bản cũ thiếu nguồn cảnh báo khi đối chiếu lệch.");
        await rewards.SuaAsync(reward with { RewardAmount = 520000.25m });
        Program.Assert(payrolls.KiemTraTrungMa(payroll_id), "Payroll add updates the BUS ArrayList with the SQL-generated ID.");
        await payrolls.SuaAsync(payroll_id, monthly_id, 200000.50m, 0, "Đã chi trả");
        Payroll saved_payroll = (await payrolls.LayDanhSachAsync()).Single(item => item.Id == payroll_id);
        Program.Assert(saved_payroll.NetSalary == 1440001.25m && saved_payroll.Status == "Đã chi trả", "Payroll update recalculates and persists.");
        payrolls.DocDanhSach();
        Payroll selected_item = payrolls.DanhSach.Cast<Payroll>().Single(item => item.Id == payroll_id);
        int payroll_index = payrolls.DanhSach.IndexOf(selected_item);
        await Program.Reject<ArgumentException>(() => Task.Run(() => payrolls.Sua(-1, saved_payroll)));
        await Program.Reject<ArgumentException>(() => Task.Run(() =>
            payrolls.Sua(payroll_index, saved_payroll with { Id = "BL_KHONG_TON_TAI" })));
        Program.Assert(ReferenceEquals(payrolls.DanhSach[payroll_index], selected_item),
            "Sửa sai vị trí hoặc đổi mã bị từ chối trước khi thay danh sách hay ghi SQL.");
        int payroll_count = (await payrolls.LayDanhSachAsync()).Count;
        await Program.Reject<ArgumentException>(() => payrolls.SuaAsync("", monthly_id, 200000.50m, 0, "Đã chi trả"));
        await Program.Reject<InvalidOperationException>(() => payrolls.SuaAsync("BL_KHONG_TON_TAI", monthly_id, 200000.50m, 0, "Đã chi trả"));
        Program.Assert(!payrolls.KiemTraTrungMa("BL_KHONG_TON_TAI"), "Failed payroll edit does not add a phantom cached record.");
        await Program.Reject<InvalidOperationException>(() => payrolls.ThemAsync(monthly_id, 200000.50m, 0, "Đã chi trả"));
        Program.Assert((await payrolls.LayDanhSachAsync()).Count == payroll_count,
            "Payroll edit never inserts, and add cannot duplicate an existing monthly payroll.");
        await Program.Reject<InvalidOperationException>(() => monthly.DeleteAsync(monthly_id));
        await Program.Reject<InvalidOperationException>(() => allowance_rules.DeleteAsync(allowance_rule_id));
        await Program.Reject<InvalidOperationException>(() => reward_rules.DeleteAsync(reward_rule_id));
        await Program.Reject<InvalidOperationException>(() => allowances.XoaAsync(allowance_id));
        Program.Assert(allowances.KiemTraTrungMa(allowance_id), "FK-blocked deletion keeps the cached allowance.");
        await payrolls.XoaAsync(payroll_id);
        Program.Assert(!payrolls.KiemTraTrungMa(payroll_id), "Successful payroll deletion removes its cached record.");
        await monthly.DeleteAsync(monthly_id);
        await attendance.DeleteAsync(day_id);
        await attendance.DeleteAsync(paid_day_id);
        await allowances.XoaAsync(allowance_id);
        await rewards.XoaAsync(reward_id);
        Program.Assert(!allowances.KiemTraTrungMa(allowance_id) && !rewards.KiemTraTrungMa(reward_id),
            "Successful allowance/reward deletions remove their cached records.");
        await allowance_rules.DeleteAsync(allowance_rule_id);
        await reward_rules.DeleteAsync(reward_rule_id);
        Console.WriteLine("PASS DEMO: all salary CRUD, exact money, payroll update and FK delete protection");

        var excel = ServiceFactory.CreateEmployeeExcelService(connection_string);
        Employee ImportEmployee(string first_name, decimal stream) => new()
        {
            LastName = "Nhập Excel",
            FirstName = first_name,
            DateOfBirth = new(1991, 3, 4),
            HireDate = new(2026, 1, 1),
            Gender = "Nữ",
            PhoneNumber = "0909876543",
            Email = "excel.audit@gmail.com",
            DepartmentId = department_id,
            PositionId = position_id,
            CurrentBaseSalary = stream,
            Status = "Đang làm việc",
            Degree = "Đại học"
        };
        string import_path = Path.Combine(OutputDirectory, "employee-import.xls");
        excel.ExportToXls(import_path, new ArrayList { ImportEmployee("Hợp lệ", 7800000), ImportEmployee("Sai lương", -1) });
        int before_import = (await employees.GetAllAsync()).Count;
        EmployeeImportResult invalid_import = await excel.ImportFromXlsAsync(import_path);
        Program.Assert(invalid_import.HasErrors && invalid_import.ImportedCount == 0 && (await employees.GetAllAsync()).Count == before_import,
            "Invalid XLS rows do not partially import preceding valid rows.");
        // Lỗi lương tối thiểu chỉ được BUS phát hiện sau khi parse tep: phải bảo đảm cả tep không ghi dở dang.
        excel.ExportToXls(import_path, new ArrayList { ImportEmployee("Đầu hợp lệ", 7800000), ImportEmployee("Dưới tối thiểu", 1) });
        try { await excel.ImportFromXlsAsync(import_path); }
        catch (ArgumentException) { }
        Program.Assert((await employees.GetAllAsync()).Count == before_import,
            "A later BUS validation error must not leave earlier Excel rows in SQL.");
        var sql_failure_first = ImportEmployee("Lô hợp lệ", 7800000);
        var last_sql_error = ImportEmployee("Sai khóa ngoại", 7800000);
        last_sql_error.DepartmentId = "PB_MISSING_AUDIT";
        await Program.Reject<InvalidOperationException>(() => employees.AddBatchAsync([sql_failure_first, last_sql_error]));
        Program.Assert((await employees.GetAllAsync()).Count == before_import && sql_failure_first.Id.Length == 0,
            "A later SQL FK error rolls back earlier batch rows and leaves model IDs unchanged.");
        excel.ExportToXls(import_path, new ArrayList { ImportEmployee("Hợp lệ", 7800000) });
        EmployeeImportResult valid_import = await excel.ImportFromXlsAsync(import_path);
        Program.Assert(!valid_import.HasErrors && valid_import.ImportedCount == 1 && (await employees.GetAllAsync()).Count == before_import + 1,
            "Excel import with empty ID generates a new employee in SQL.");
        Employee imported = (await employees.GetAllAsync()).Single(item => item.Email == "excel.audit@gmail.com");
        await EmployeeContractCases.VerifyContractsAsync(connection_string, imported.Id, imported.HireDate, imported.CurrentBaseSalary);
        Program.Assert(imported.DepartmentId == department_id && imported.PositionId == position_id && imported.FirstName == "Hợp lệ", "Excel round trip preserves Unicode, FKs and amounts.");
        await EmployeeContractCases.DeleteAsync(connection_string, imported.Id, employee_id);
        await employees.DeleteAsync(imported.Id);
        await employees.DeleteAsync(employee_id);
        await positions.DeleteAsync(position_id);
        await departments.DeleteAsync(department_id);
        Console.WriteLine("PASS DEMO: employee XLS export/import, generated IDs, validation and cleanup");
    }

    // Đọc từng dich_vu đúng như các man_hinh đang gọi; không chạy XacMinhSqlAsync trên co_so_du_lieu người dùng.
    public static async Task ReadLiveAsync(string connection_string)
    {
        Directory.CreateDirectory(OutputDirectory);
        async Task<List<T>> Read<T>(string name, Func<Task<List<T>>> action)
        {
            var timer = Stopwatch.StartNew();
            var records = await action();
            Console.WriteLine($"PASS LIVE: {name}: {records.Count} records ({timer.ElapsedMilliseconds} ms)");
            return records;
        }
        var employees = await Read("Employees", () => ServiceFactory.CreateEmployeeService(connection_string).GetAllAsync());
        await Read("Departments", () => ServiceFactory.CreateDepartmentService(connection_string).GetAllAsync());
        await Read("Positions", () => ServiceFactory.CreatePositionService(connection_string).GetAllAsync());
        await Read("Projects", () => ServiceFactory.CreateProjectService(connection_string).GetAllAsync());
        await Read("ProjectDetails", () => ServiceFactory.CreateProjectDetailService(connection_string).GetAllAsync());
        await Read("ProjectTasks", () => ServiceFactory.CreateProjectTaskService(connection_string).GetAllAsync());
        await Read("Assignments", () => ServiceFactory.CreateAssignmentService(connection_string).GetAllAsync());
        await Read("Attendance", () => ServiceFactory.CreateAttendanceService(connection_string).GetAllAsync());
        await Read("AttendanceStatuses", () => ServiceFactory.CreateAttendanceStatusService(connection_string).GetAllAsync());
        var monthly = await Read("MonthlyAttendance", () => ServiceFactory.CreateMonthlyAttendanceService(connection_string).GetAllAsync());
        var payroll = await Read("Payroll", () => ServiceFactory.CreatePayrollService(connection_string).LayDanhSachAsync());
        await Read("SeniorityAllowanceRules", () => ServiceFactory.CreateSeniorityAllowanceRuleService(connection_string).GetAllAsync());
        await Read("EmployeeSeniorityAllowances", () => ServiceFactory.CreateEmployeeSeniorityAllowanceService(connection_string).LayDanhSachAsync());
        await Read("RewardRules", () => ServiceFactory.CreateRewardRuleService(connection_string).GetAllAsync());
        await Read("EmployeeRewards", () => ServiceFactory.CreateEmployeeRewardService(connection_string).LayDanhSachAsync());
        await Read("SystemParameters", () => ServiceFactory.CreateSystemParameterService(connection_string).GetAllAsync());
        var monthly_service = ServiceFactory.CreateMonthlyAttendanceService(connection_string);
        MonthlyAttendance sample_month = monthly.First();
        var monthly_result = await monthly_service.CalculateAsync(sample_month.EmployeeId, sample_month.Month, sample_month.Year, sample_month.StandardWorkDays);
        Program.Assert(monthly_result.PayrollWorkDays >= 0, "Live monthly calculation works without saving.");
        var sample_payroll = payroll.First();
        var payroll_result = await ServiceFactory.CreatePayrollService(connection_string).TinhLuongAsync(sample_payroll.MonthlyAttendanceId,
            sample_payroll.PositionAllowance, sample_payroll.Penalty, sample_payroll.Status);
        Program.Assert(payroll_result.NetSalary >= 0, "Live payroll preview works without saving.");
        Console.WriteLine("PASS LIVE: monthly/payroll calculation previews without writes");
        string employee_path = Path.Combine(OutputDirectory, "live-employees.xls");
        ServiceFactory.CreateEmployeeExcelService(connection_string).ExportToXls(employee_path, new ArrayList(employees));
        Program.Assert(ReadXls(employee_path).Count == employees.Count + 1, "Live employee Excel preserves all rows.");
        var statistics = ServiceFactory.CreateStatisticsService(connection_string);
        foreach (var definition in StatisticsBUS.Reports)
        {
            var dashboard = await statistics.GetDashboardAsync(definition.Key, new ProjectStatisticsDashboardFilter
            {
                Year = 2026,
                FromDate = new(2026, 1, 1),
                ToDate = new(2026, 12, 31),
                Interval = "QUARTER"
            });
            Program.Assert(dashboard.Rows.Sum(item => item.First) == dashboard.RangeTotals[0]
                && dashboard.Rows.Sum(item => item.Second) == dashboard.RangeTotals[1]
                && dashboard.Rows.Sum(item => item.Third) == dashboard.RangeTotals[2], "Statistics grid/chart/export totals agree.");
            string xls_path = Path.Combine(OutputDirectory, definition.Key + ".xls");
            string pdf_path = Path.Combine(OutputDirectory, definition.Key + ".pdf");
            new ProjectStatisticsExcelBUS().ExportToXls(xls_path, dashboard);
            Program.Assert(ReadXls(xls_path).Count == dashboard.Rows.Count + 6, "Exported report Excel includes all data rows and totals.");
            var pdf = new ProjectPdfReportBUS();
            if (dashboard.ProjectSummary is { } summary) pdf.ExportSummaryToPdf(pdf_path, summary);
            else pdf.ExportDashboardToPdf(pdf_path, dashboard);
            string pdf_header = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(pdf_path).AsSpan(0, 8));
            Program.Assert(pdf_header.StartsWith("%PDF-") && new FileInfo(pdf_path).Length > 1000, "PDF exports a nonempty PDF document.");
            Console.WriteLine($"PASS LIVE: {definition.Key}: statistics + Excel round trip + PDF ({dashboard.Rows.Count} rows)");
        }
        Console.WriteLine($"Demo audit artifacts: {OutputDirectory}");
    }

    private static List<List<string>> ReadXls(string file_path)
    {
        var codec = typeof(EmployeeExcelBUS).Assembly.GetType("BUS.XlsWorkbookCodec")!;
        return (List<List<string>>)codec.GetMethod("ReadXlsRows", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [file_path])!;
    }
}
