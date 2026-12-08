using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace HumanResourceManagement.Tests;

internal static class SqlIntegration
{
    public static async Task RunAsync(bool full_audit = false)
    {
        // Tạo co_so_du_lieu kiểm thử riêng theo GUID; không dùng co_so_du_lieu trong HRM_CONNECTION_STRING.
        string database_name = "EMS_ProjectTests_" + Guid.NewGuid().ToString("N");
        var master_builder = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("HRM_TEST_SQL_SERVER") ?? @"(localdb)\CodexEMSProjectTests",
            InitialCatalog = "master",
            IntegratedSecurity = true,
            Encrypt = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15
        };
        string master_connection = master_builder.ConnectionString;
        var builder = new SqlConnectionStringBuilder(master_connection) { InitialCatalog = database_name };
        string test_connection = builder.ConnectionString;
        bool created = false;
        bool succeeded = false;
        try
        {
            await ExecuteAsync(master_connection, $"CREATE DATABASE [{database_name}];");
            created = true;
            string origin = FindRepositoryRoot();
            foreach (string file in new[] { "01_CreateDatabase.sql", "02_SeedData.sql",
                "03_ProjectManagement.sql", "04_ProjectManagementSeed.sql",
                "03_ProjectManagement.sql", "04_ProjectManagementSeed.sql",
                "05_SalaryInformation.sql", "07_HumanResourcesAndSettingsUpgrade.sql",
                "09_SingleBusinessKeys.sql", "14_PayrollSourceDetails.sql", "15_PenaltyRules.sql", "15_PenaltyRules.sql",
                "21_PayrollRuleEligibilityAndProjectMembers.sql" })
            {
                string script = await File.ReadAllTextAsync(Path.Combine(origin, "database", file));
                script = script.Replace("HumanResourceManagement", database_name);
                using var connection = new SqlConnection(test_connection);
                await connection.OpenAsync();
                foreach (string batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(batch)) continue;
                    using var command = new SqlCommand(batch, connection);
                    await command.ExecuteNonQueryAsync();
                }
            }
            await TableRenameCases.RunAsync(test_connection, origin);
            await VerifyCrudAsync(test_connection);
            await VerifyEmployeeCodePreviewAsync(test_connection);
            await VerifyDepartmentCodePreviewAsync(test_connection);
            await VerifyPositionCodePreviewAsync(test_connection);
            await VerifyPayrollWithoutContractAsync(test_connection);
            await EmployeeMembershipCases.RunSqlAsync(test_connection);
            await MonthlyAttendanceEntryCases.RunSqlAsync(test_connection);
            await CreationPeriodCases.RunSqlAsync(test_connection);
            await PenaltyRuleCases.RunSqlAsync(test_connection);
            await PenaltyInfoCases.RunSqlAsync(test_connection);
            await PenaltyReasonSeedCases.RunAsync(test_connection, origin);
            await PenaltySampleCases.RunAsync(test_connection, origin);
            await EmployeeContractCases.RunAsync(test_connection, origin);
            if (full_audit) await DemoReadinessCases.VerifySqlAsync(test_connection);
            await HalfDayAttendanceCases.RunSqlAsync(test_connection, origin);
            await CompanyPayrollCases.RunSqlAsync(test_connection);
            succeeded = true;
        }
        finally
        {
            if (created)
            {
                SqlConnection.ClearAllPools();
                if (succeeded && Environment.GetEnvironmentVariable("HRM_KEEP_TEST_DATABASE") == "1")
                {
                    // Giữ dữ liệu tạm khi cần mở GUI để kiểm tra trực quan.
                    Console.WriteLine($"UI test database: {database_name}");
                    await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "test-database.txt"), database_name);
                }
                else
                {
                    // Tên chỉ được sinh từ GUID phía trên, không nhận đầu vào người dùng.
                    await ExecuteAsync(master_connection,
                        $"ALTER DATABASE [{database_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database_name}];");
                }
            }
        }
    }

    private static async Task VerifyCrudAsync(string connection_string)
    {
        var projects = ServiceFactory.CreateProjectService(connection_string);
        var details = ServiceFactory.CreateProjectDetailService(connection_string);
        var tasks = ServiceFactory.CreateProjectTaskService(connection_string);
        var assignments = ServiceFactory.CreateAssignmentService(connection_string);
        var lookups = ServiceFactory.CreateProjectLookupService(connection_string);
        string department_id = (await lookups.GetDepartmentsAsync()).First().Id;
        string employee_id = (await lookups.GetEmployeesAsync()).First().Id;
        Program.Assert((await projects.GetAllAsync()).Count == 1, "Seed scripts must be repeatable.");
        string project_preview = await projects.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(project_preview, @"^DA\d{3,}$") && project_preview == await projects.GetNextIdPreviewAsync(),
            "Project preview uses DA and repeated reads do not consume sequence values.");
        var project = new Project
        {
            Name = "Dự án '); DROP TABLE dbo.DuAn;--",
            Description = "Kiểm thử tiếng Việt",
            DepartmentId = department_id,
            ManagerId = employee_id,
            Budget = 123456789.12m,
            StartDate = new DateTime(2026, 11, 1),
            Deadline = new DateTime(2026, 12, 1),
            Status = "Đang làm"
        };
        project.Id = await projects.SaveAsync(project);
        Program.Assert(project.Id == project_preview, "SQL generates the project ID shown in the preview.");
        string next_project_preview = await projects.GetNextIdPreviewAsync();
        Program.Assert(next_project_preview != project.Id, "Project preview advances after inserting.");
        var saved_project = (await projects.GetAllAsync()).Single(x => x.Id == project.Id);
        Program.Assert(saved_project.Name == project.Name && saved_project.Budget == project.Budget &&
            saved_project.EndDate == null && saved_project.DepartmentName.Length > 0 &&
            saved_project.ManagerName.Length > 0, "Project mapping, Unicode and SQL parameters.");
        project.Description = "Đã sửa";
        project.EndDate = project.Deadline.AddDays(1);
        await projects.SaveAsync(project);
        saved_project = (await projects.GetAllAsync()).Single(x => x.Id == project.Id);
        Program.Assert(saved_project.Description == "Đã sửa" && saved_project.EndDate == project.EndDate, "Update project.");
        Program.Assert(next_project_preview == await projects.GetNextIdPreviewAsync(), "Updating a project does not consume its next ID.");

        var detail = new ProjectDetail
        {
            ProjectId = project.Id,
            CompletionPercentage = 12.34m,
            Status = "Nhập tay",
            Allowance = 123456.78m,
            Bonus = 987654.32m
        };
        string detail_preview = await details.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(detail_preview, @"^CTDA\d{3,}$") && detail_preview == await details.GetNextIdPreviewAsync(),
            "Detail preview uses CTDA without consuming sequence values.");
        detail.Id = await details.SaveAsync(detail);
        Program.Assert(detail.Id == detail_preview, "SQL generates the displayed detail ID on insert.");
        string next_detail_preview = await details.GetNextIdPreviewAsync();
        Program.Assert(next_detail_preview != detail.Id, "Detail preview advances after inserting.");
        detail.Bonus = 765432.10m;
        await details.SaveAsync(detail);
        Program.Assert(next_detail_preview == await details.GetNextIdPreviewAsync(), "Updating a detail does not consume its next ID.");
        var saved_detail = (await details.GetAllAsync()).Single(x => x.Id == detail.Id);
        Program.Assert(saved_detail.Allowance == detail.Allowance && saved_detail.Bonus == detail.Bonus &&
            saved_detail.ProjectName == project.Name, "Manual money and detail joins.");

        var task = new ProjectTask
        {
            ProjectDetailId = detail.Id,
            Name = "Công việc A",
            Description = "Mô tả A",
            Type = "Lập trình",
            Priority = "Cao",
            EstimatedHours = 15.25m,
            StartDate = project.StartDate,
            Deadline = project.Deadline,
            Status = "Chờ",
            Notes = "Ghi chú",
            CompletionPercentage = 23.45m
        };
        string task_preview = await tasks.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(task_preview, @"^CVIEC\d{3,}$") && task_preview == await tasks.GetNextIdPreviewAsync(),
            "Task preview uses CVIEC without consuming codes on repeated reads.");
        task.Id = await tasks.SaveAsync(task);
        Program.Assert(task.Id == task_preview, "Task insert uses the previewed SQL-generated ID.");
        string next_task_preview = await tasks.GetNextIdPreviewAsync();
        Program.Assert(next_task_preview != task.Id, "Task preview advances after inserting.");
        task.CompletedDate = task.Deadline.AddDays(1);
        task.Notes = "Ghi chú mới";
        await tasks.SaveAsync(task);
        Program.Assert(next_task_preview == await tasks.GetNextIdPreviewAsync(), "Task updates retain the current code sequence.");
        var saved_task = (await tasks.GetAllAsync()).Single(x => x.Id == task.Id);
        Program.Assert(saved_task.CompletedDate == task.CompletedDate && saved_task.Notes == task.Notes &&
            saved_task.EstimatedHours == task.EstimatedHours && saved_task.ProjectId == project.Id && saved_task.ProjectName == project.Name, "Task mapping.");

        var assignment = new Assignment
        {
            TaskId = task.Id,
            EmployeeId = employee_id,
            AssignedDate = project.StartDate,
            StartDate = project.StartDate,
            Deadline = project.Deadline,
            CompletionPercentage = 34.56m,
            Status = "Tạm dừng",
            Notes = "Không tự tính tiến độ"
        };
        string assignment_preview = await assignments.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(assignment_preview, @"^PC\d{3,}$") && assignment_preview == await assignments.GetNextIdPreviewAsync(),
            "Assignment preview uses PC without consuming codes on repeated reads.");
        assignment.Id = await assignments.SaveAsync(assignment);
        Program.Assert(assignment.Id == assignment_preview, "Assignment insert uses the previewed SQL-generated ID.");
        string next_assignment_preview = await assignments.GetNextIdPreviewAsync();
        Program.Assert(next_assignment_preview != assignment.Id, "Assignment preview advances after inserting.");
        assignment.CompletedDate = assignment.Deadline.AddDays(3);
        await assignments.SaveAsync(assignment);
        Program.Assert(next_assignment_preview == await assignments.GetNextIdPreviewAsync(), "Assignment updates retain the current code sequence.");
        var saved_assignment = (await assignments.GetAllAsync()).Single(x => x.Id == assignment.Id);
        Program.Assert(saved_assignment.CompletionPercentage == 34.56m && saved_assignment.Status == "Tạm dừng" &&
            saved_assignment.CompletedDate == assignment.CompletedDate && saved_assignment.TaskName == task.Name &&
            saved_assignment.ProjectId == project.Id && saved_assignment.ProjectName == project.Name && saved_assignment.EmployeeName.Length > 0, "Assignment mapping.");
        saved_detail = (await details.GetAllAsync()).Single(x => x.Id == detail.Id);
        saved_task = (await tasks.GetAllAsync()).Single(x => x.Id == task.Id);
        Program.Assert(saved_detail.CompletionPercentage == 12.34m && saved_task.CompletionPercentage == 23.45m &&
            saved_detail.Bonus == 765432.10m && saved_detail.Status == "Nhập tay", "Children must not recalculate parents.");

        await Program.Reject<InvalidOperationException>(() => projects.DeleteAsync(project.Id));
        await Program.Reject<InvalidOperationException>(() => details.DeleteAsync(detail.Id));
        await Program.Reject<InvalidOperationException>(() => tasks.DeleteAsync(task.Id));
        await assignments.DeleteAsync(assignment.Id);
        await Program.Reject<InvalidOperationException>(() => assignments.DeleteAsync(assignment.Id));
        await Program.Reject<InvalidOperationException>(() => assignments.SaveAsync(assignment));
        await tasks.DeleteAsync(task.Id);
        await details.DeleteAsync(detail.Id);
        await projects.DeleteAsync(project.Id);
        Program.Assert((await projects.GetAllAsync()).All(x => x.Id != project.Id), "Delete child to parent.");
        detail.Id = "";
        await Program.Reject<InvalidOperationException>(() => details.SaveAsync(detail));
        await Program.Reject<SqlException>(() => ExecuteAsync(connection_string,
            $"UPDATE dbo.ChiTietDuAn SET CompletionPercentage = 101 WHERE ProjectDetail_ID = (SELECT MIN(ProjectDetail_ID) FROM dbo.ChiTietDuAn);"));
        await Program.Reject<SqlException>(() => ExecuteAsync(connection_string,
            $"UPDATE dbo.ChiTietDuAn SET Allowance = -1 WHERE ProjectDetail_ID = (SELECT MIN(ProjectDetail_ID) FROM dbo.ChiTietDuAn);"));
        await Program.Reject<SqlException>(() => ExecuteAsync(connection_string,
            $"UPDATE dbo.CongViec SET Deadline = DATEADD(day, -1, StartDate);"));
    }

    private static async Task VerifyEmployeeCodePreviewAsync(string connection_string)
    {
        // Chỉ ghi trong co_so_du_lieu kiểm thử GUID; không tiêu thụ mã ở co_so_du_lieu người dùng.
        var service = ServiceFactory.CreateEmployeeService(connection_string);
        string preview = await service.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(preview, @"^NV\d{3,}$"), "Employee preview must use the NV prefix.");
        Program.Assert(await service.GetNextIdPreviewAsync() == preview, "Reading the next code must not consume the sequence.");
        Employee NewEmployee() => new()
        {
            Id = "NV999999",
            LastName = "Kiểm thử",
            FirstName = "Tự sinh",
            DateOfBirth = new DateTime(1990, 1, 1),
            HireDate = new DateTime(2026, 1, 1),
            CurrentBaseSalary = 6000000,
            PhoneNumber = "0909876543"
        };
        string first_id = await service.AddAsync(NewEmployee());
        Program.Assert(first_id == preview, "SQL generates the displayed code and ignores caller-supplied IDs on insert.");
        string next_preview = await service.GetNextIdPreviewAsync();
        Program.Assert(next_preview != first_id && next_preview == await service.GetNextIdPreviewAsync(),
            "After saving, preview advances once and remains stable across repeated reads.");
        string[] concurrent_ids = await Task.WhenAll(service.AddAsync(NewEmployee()), service.AddAsync(NewEmployee()));
        Program.Assert(concurrent_ids.Distinct().Count() == 2 && concurrent_ids.All(id => id != first_id),
            "Concurrent inserts must receive different SQL-generated codes.");
        await EmployeeContractCases.DeleteAsync(connection_string, concurrent_ids.Append(first_id).ToArray());
        await service.DeleteAsync(first_id);
        foreach (string id in concurrent_ids) await service.DeleteAsync(id);
    }

    private static async Task VerifyDepartmentCodePreviewAsync(string connection_string)
    {
        var service = ServiceFactory.CreateDepartmentService(connection_string);
        string preview = await service.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(preview, @"^PB\d{3,}$") && preview == await service.GetNextIdPreviewAsync(),
            "Department code preview uses PB and does not consume the sequence.");
        Department NewDepartment(string name) => new() { Id = "PB999999", Name = name, Description = "Kiểm thử mã tự động" };
        string first_id = await service.AddAsync(NewDepartment("Phòng kiểm thử tự sinh"));
        Program.Assert(first_id == preview, "SQL generates the department code and ignores a caller-supplied ID.");
        string next_preview = await service.GetNextIdPreviewAsync();
        Program.Assert(next_preview != first_id && next_preview == await service.GetNextIdPreviewAsync(), "Department preview advances only on save.");
        string[] concurrent_ids = await Task.WhenAll(service.AddAsync(NewDepartment("Phòng đồng thời 1")), service.AddAsync(NewDepartment("Phòng đồng thời 2")));
        Program.Assert(concurrent_ids.Distinct().Count() == 2 && concurrent_ids.All(id => id != first_id), "Concurrent department inserts receive unique codes.");
        string linked_id = (await ServiceFactory.CreateEmployeeService(connection_string).GetAllAsync()).First(item => item.DepartmentId is not null).DepartmentId!;
        await Program.Reject<InvalidOperationException>(() => service.DeleteAsync(linked_id));
        await service.DeleteAsync(first_id);
        foreach (string id in concurrent_ids) await service.DeleteAsync(id);
    }

    private static async Task VerifyPositionCodePreviewAsync(string connection_string)
    {
        var service = ServiceFactory.CreatePositionService(connection_string);
        string preview = await service.GetNextIdPreviewAsync();
        Program.Assert(Regex.IsMatch(preview, @"^CV\d{3,}$") && preview == await service.GetNextIdPreviewAsync(),
            "Position preview uses CV without consuming sequence values.");
        Position NewPosition(string name) => new() { Id = "CV999999", Name = name, Description = "Kiểm thử chức vụ", AllowanceAmount = 1500000.25m };
        string first_id = await service.AddAsync(NewPosition("Chức vụ tự sinh"));
        Program.Assert(first_id == preview, "SQL generates position IDs, ignoring caller-supplied IDs on insert.");
        var saved = (await service.GetAllAsync()).Single(item => item.Id == first_id);
        Program.Assert(saved.AllowanceAmount == 1500000.25m && saved.Description == "Kiểm thử chức vụ", "Save complete position fields and decimal allowance.");
        saved.AllowanceAmount = 1600000.75m;
        await service.UpdateAsync(saved);
        Program.Assert((await service.GetAllAsync()).Single(item => item.Id == first_id).AllowanceAmount == 1600000.75m, "Update allowance while retaining the generated ID.");
        string next_preview = await service.GetNextIdPreviewAsync();
        string expected_next = "CV" + (long.Parse(first_id[2..]) + 1).ToString("000", System.Globalization.CultureInfo.InvariantCulture);
        Program.Assert(next_preview == expected_next && next_preview == await service.GetNextIdPreviewAsync(), "Updates and preview reads do not advance position codes.");
        string[] concurrent_ids = await Task.WhenAll(service.AddAsync(NewPosition("Chức vụ đồng thời 1")), service.AddAsync(NewPosition("Chức vụ đồng thời 2")));
        Program.Assert(concurrent_ids.Distinct().Count() == 2 && concurrent_ids.All(id => id != first_id), "Concurrent inserts receive different position IDs.");
        string linked_id = (await ServiceFactory.CreateEmployeeService(connection_string).GetAllAsync()).First(item => item.PositionId is not null).PositionId!;
        await Program.Reject<InvalidOperationException>(() => service.DeleteAsync(linked_id));
        await service.DeleteAsync(first_id);
        foreach (string id in concurrent_ids) await service.DeleteAsync(id);
    }

    private static async Task VerifyPayrollWithoutContractAsync(string connection_string)
    {
        // Mô phỏng hồ sơ cũ thiếu hợp đồng, vẫn tính lương từ hồ sơ được.
        var employees = ServiceFactory.CreateEmployeeService(connection_string);
        string employee_id = await employees.AddAsync(new Employee
        {
            LastName = "Kiểm thử",
            FirstName = "Lương",
            DateOfBirth = new DateTime(1990, 1, 1),
            HireDate = new DateTime(2026, 1, 1),
            CurrentBaseSalary = 6000000,
            PhoneNumber = "0909876543"
        });
        await EmployeeContractCases.DeleteAsync(connection_string, employee_id);
        var connection_factory = new MyConnection(connection_string);
        var statuses = ServiceFactory.CreateAttendanceStatusService(connection_string);
        string status_id = await SaveWithPreviewAsync("TTCC", statuses.GetNextIdPreviewAsync,
            () => statuses.SaveAsync(new AttendanceStatusInfo { AttendanceStatus = "Kiểm thử chế độ", Description = "Đủ thông tin Unicode" }));
        var attendance = ServiceFactory.CreateAttendanceService(connection_string);
        string attendance_id = await SaveWithPreviewAsync("CC", attendance.GetNextIdPreviewAsync,
            () => attendance.SaveAsync(new Attendance
            {
                EmployeeId = employee_id,
                AttendanceStatusId = status_id,
                WorkDate = new DateTime(2026, 1, 14),
                CheckIn = new TimeSpan(8, 0, 0),
                CheckOut = new TimeSpan(17, 0, 0)
            }));
        Program.Assert((await attendance.GetAllAsync()).Single(item => item.Id == attendance_id).CheckOut == new TimeSpan(17, 0, 0), "Daily attendance fields round-trip.");
        var allowance_rules = ServiceFactory.CreateSeniorityAllowanceRuleService(connection_string);
        string allowance_rule_id = await SaveWithPreviewAsync("QDPC", allowance_rules.GetNextIdPreviewAsync,
            () => allowance_rules.SaveAsync(new SeniorityAllowanceRule
            {
                Name = "Quy định phụ cấp kiểm thử",
                Description = "Ghi chú",
                MinimumWorkDays = 10.25m,
                EligibilityCondition = "Điều kiện",
                AllowanceAmount = 200000.25m
            }));
        var reward_rules = ServiceFactory.CreateRewardRuleService(connection_string);
        string reward_rule_id = await SaveWithPreviewAsync("QDT", reward_rules.GetNextIdPreviewAsync,
            () => reward_rules.SaveAsync(new RewardRule
            {
                Name = "Quy định thưởng kiểm thử",
                Description = "Ghi chú",
                MinimumWorkDays = 10.25m,
                RewardCondition = "Điều kiện",
                RewardAmount = 500000.25m,
                EffectiveDate = new DateTime(2026, 1, 1)
            }));
        PhuCapNhanVienBUS allowances = ServiceFactory.CreateEmployeeSeniorityAllowanceService(connection_string);
        string allowance_id = await SaveWithPreviewAsync("PCNV", allowances.XemMaKeTiepAsync,
            () => allowances.ThemAsync(new EmployeeAllowance
            {
                EmployeeId = employee_id,
                AllowanceRuleId = allowance_rule_id,
                AllowanceAmount = 200000.25m,
                StartDate = new DateTime(2026, 1, 1),
                EndDate = new DateTime(2026, 1, 31),
                Reason = "Kiểm thử",
                PaymentStatus = "Chờ chi trả"
            }));
        KhenThuongNhanVienBUS rewards = ServiceFactory.CreateEmployeeRewardService(connection_string);
        string reward_id = await SaveWithPreviewAsync("KT", rewards.XemMaKeTiepAsync,
            () => rewards.ThemAsync(new EmployeeReward
            {
                EmployeeId = employee_id,
                RewardRuleId = reward_rule_id,
                RewardAmount = 500000.25m,
                RewardDate = new DateTime(2026, 1, 14),
                Reason = "Kiểm thử",
                PaymentStatus = "Chờ chi trả"
            }));
        Program.Assert((await allowances.LayDanhSachAsync()).Single(item => item.Id == allowance_id).AllowanceAmount == 200000.25m
            && (await rewards.LayDanhSachAsync()).Single(item => item.Id == reward_id).RewardAmount == 500000.25m, "Employee allowance/reward preserve decimal amounts.");
        var monthly_dao = new MonthlyAttendanceDAO(connection_factory);
        string monthly_id = await SaveWithPreviewAsync("CCT", monthly_dao.GetNextIdPreviewAsync, () => monthly_dao.SaveAsync(new MonthlyAttendance
        {
            EmployeeId = employee_id,
            Month = 11,
            Year = 2026,
            StandardWorkDays = 26,
            ActualWorkDays = 13,
            PayrollWorkDays = 13
        }));
        BangLuongBUS payrolls = ServiceFactory.CreatePayrollService(connection_string);
        Payroll calculated = await payrolls.TinhLuongAsync(monthly_id, 500000, 100000, "Chờ chi trả");
        Program.Assert(calculated.BaseSalary == 6000000 && calculated.NetSalary == 3400000,
            "Payroll uses the employee's current salary without requiring a contract.");
        string payroll_id = await SaveWithPreviewAsync("BL", payrolls.XemMaKeTiepAsync,
            () => payrolls.ThemAsync(monthly_id, 500000, 100000, "Chờ chi trả"));
        Program.Assert((await payrolls.LayDanhSachAsync()).Single(item => item.Id == payroll_id).NetSalary == 3400000,
            "Payroll without a contract can be saved and reloaded.");
        await payrolls.XoaAsync(payroll_id);
        await monthly_dao.DeleteAsync(monthly_id);
        await attendance.DeleteAsync(attendance_id);
        await allowances.XoaAsync(allowance_id);
        await rewards.XoaAsync(reward_id);
        await allowance_rules.DeleteAsync(allowance_rule_id);
        await reward_rules.DeleteAsync(reward_rule_id);
        await statuses.DeleteAsync(status_id);
        await employees.DeleteAsync(employee_id);
    }

    private static async Task<string> SaveWithPreviewAsync(string prefix, Func<Task<string>> preview, Func<Task<string>> save)
    {
        string next_id = await preview();
        Program.Assert(Regex.IsMatch(next_id, "^" + prefix + @"\d{3,}$") && next_id == await preview(),
            prefix + " preview is formatted and does not consume sequence values.");
        string saved_id = await save();
        Program.Assert(saved_id == next_id && await preview() != saved_id, prefix + " SQL default matches its preview and advances only on insert.");
        return saved_id;
    }

    private static async Task ExecuteAsync(string connection_string, string sql)
    {
        using var connection = new SqlConnection(connection_string);
        await connection.OpenAsync();
        using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "HumanResourceManagement.sln")))
                return directory.FullName;
            directory = directory.Parent;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục solution.");
    }
}
