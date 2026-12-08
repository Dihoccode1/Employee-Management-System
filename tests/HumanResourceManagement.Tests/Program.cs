using System.Collections;
using BUS;
using DAO;

namespace HumanResourceManagement.Tests;

internal static class Program
{
    private static int _passed;

    private static async Task Main(string[] args)
    {
        // Chế độ này chỉ đọc co_so_du_lieu đang cấu hình và xuất tệp kiểm tra vào bin/DemoAuditFiles.
        if (args.Contains("--live-read"))
        {
            string connection_string = Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
                ?? throw new InvalidOperationException("Cần HRM_CONNECTION_STRING cho kiểm tra chỉ đọc.");
            await DemoReadinessCases.ReadLiveAsync(connection_string);
            return;
        }
        await Check("Project: validation, insert and update", TestProjectsAsync);
        await Check("Detail: manual money and progress", TestDetailsAsync);
        await Check("Task: date, hours and percentage validation", TestTasksAsync);
        await Check("Assignment: employee and manual state", TestAssignmentsAsync);
        await Check("Search: ArrayList, empty term, case and no mutation", TestSearchAsync);
        await Check("Employee filters: AND, OR, NOT, ranges and empty input", EmployeeSearchCases.RunAsync);
        await Check("Gán nhân viên có sẵn: kiểm tra mã phòng ban/chức vụ", EmployeeMembershipCases.ValidateAsync);
        await Check("Department filters: code, name, description, AND/OR/NOT", DepartmentCases.RunAsync);
        await Check("Position filters: text, allowance range and AND/OR/NOT", PositionCases.RunAsync);
        await Check("Project filters: lookup IDs, budget, dates and AND/OR/NOT", ProjectFilterCases.RunAsync);
        await Check("Task filters: text, detail, progress, dates and AND/OR/NOT", WorkSearchCases.TasksAsync);
        await Check("Assignment filters: employee/task, progress, score, dates and AND/OR/NOT", WorkSearchCases.AssignmentsAsync);
        await Check("Detail filters: project scope, progress, allowance and bonus", WorkSearchCases.DetailsAsync);
        await Check("Salary filters: numeric operators, AND/OR/NOT and validation", SalaryModesCases.SalarySearchAsync);
        await Check("Lọc bảng lương: kỳ, trạng thái, phạt, các khoản tiền, AND/OR/NOT", PayrollFilterCases.RunAsync);
        await Check("Lương năm: cộng số tháng đã lưu, đúng nhân viên/năm, trạng thái và xuất Excel năm", AnnualPayrollCases.RunAsync);
        await Check("Bảng lương công ty: kỳ, tổng tiền, dự án, thiếu công và xuất Excel", CompanyPayrollCases.RunAsync);
        await Check("Bộ lọc riêng 6 bảng lương/công/quy định: danh sách, khoảng số/ngày, AND/OR/NOT", SalaryInfoFilterCases.RunAsync);
        await Check("Tìm nhanh nhân viên: gợi ý mã/tên, không dấu, trùng tên và chọn đúng mã", EmployeeQuickSearchCases.RunAsync);
        await Check("Thông tin phạt Main–Sub: tổng hợp theo nhân viên, kỳ phạt và kỳ được thêm", PenaltyMainSubCases.RunAsync);
        await Check("Tìm theo tên và trả ArrayList trong 3 BUS lương", SalaryModesCases.SearchNamesInSalaryServicesAsync);
        await Check("Giải thích nguồn của từng khoản lương", SalaryExplanationCases.RunAsync);
        await Check("Xuất PDF chi tiết: font Unicode, nội dung dài nhiều trang và dữ liệu đầu vào", RecordDetailsPdfCases.RunAsync);
        await Check("Xuất chi tiết lương Excel: nhiều dự án, Unicode, số tiền lẻ", PayrollDetailsExportCases.RunAsync);
        await Check("Xuất kết quả tìm Excel: đúng phạm vi, ghi chú dài, ô số và kết quả rỗng", RecordListExcelCases.RunAsync);
        await Check("Attendance filters: status scope, employees and dates", SalaryModesCases.AttendanceSearchAsync);
        await Check("Attendance status filters: code, name and description", SalaryModesCases.StatusSearchAsync);
        await Check("Nhập công tháng: lịch, tổng ngày, phân loại nghỉ và công tính lương", MonthlyAttendanceEntryCases.RunAsync);
        await Check("Giới hạn tháng khi Thêm: tháng cũ/hiện tại, chặn tương lai, cho kế hoạch dự kiến", CreationPeriodCases.RunAsync);
        await Check("Statistics: periods, date boundaries, totals and Excel", StatisticsCases.RunAsync);
        await Check("HR statistics: payroll, departments, hires and attendance", HrStatisticsCases.RunAsync);
        if (args.Contains("--sql") || args.Contains("--demo-audit"))
            await Check("SQL: scripts, CRUD, foreign keys and manual values",
                () => SqlIntegration.RunAsync(args.Contains("--demo-audit")));
        Console.WriteLine($"Passed {_passed} test groups.");
    }

    private static async Task Check(string name, Func<Task> action)
    {
        await action();
        _passed++;
        Console.WriteLine($"PASS: {name}");
    }

    internal static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    internal static async Task Reject<TException>(Func<Task> action) where TException : Exception
    {
        try { await action(); }
        catch (TException) { return; }
        throw new Exception($"Expected {typeof(TException).Name}.");
    }

    private static async Task TestProjectsAsync()
    {
        var dao = new FakeProjectDAO();
        var service = new ProjectBUS(dao);
        Project Valid() => new()
        {
            Name = "  Dự án A  ",
            Status = " Đang làm ",
            DepartmentId = "1",
            ManagerId = "2",
            StartDate = new DateTime(2026, 11, 1),
            Deadline = new DateTime(2026, 11, 30)
        };
        var item = Valid();
        Assert(await service.SaveAsync(item) == "7", "Insert must return new identity.");
        Assert(item.Name == "Dự án A" && item.Status == "Đang làm", "Trim text.");
        item.Id = "5";
        Assert(await service.SaveAsync(item) == "5", "Update must preserve identity.");
        foreach (Action<Project> changed in new Action<Project>[]
        {
            x => x.Name = " ", x => x.Name = new string('a', 201), x => x.Status = "",
            x => x.DepartmentId = "", x => x.ManagerId = "", x => x.Budget = -1,
            x => x.Budget = 0.001m, x => x.Budget = 10000000000000000m,
            x => x.Deadline = x.StartDate.AddDays(-1), x => x.EndDate = x.StartDate.AddDays(-1),
            x => x.Id = null!, x => x.Description = new string('a', 2001)
        })
        {
            item = Valid(); changed(item);
            await Reject<ArgumentException>(() => service.SaveAsync(item));
        }
        Assert(dao.WriteCount == 2, "Invalid input must not reach DAO.");
        item = Valid(); item.EndDate = item.Deadline.AddDays(5);
        await service.SaveAsync(item);
        await Reject<ArgumentException>(() => service.DeleteAsync(""));
        await service.DeleteAsync("5");
        Assert(dao.WriteCount == 4, "Allow late completion and valid delete.");
    }

    private static async Task TestDetailsAsync()
    {
        var dao = new FakeProjectDetailDAO();
        var service = new ProjectDetailBUS(dao);
        var item = new ProjectDetail
        {
            ProjectId = "1",
            Status = "Tùy nhập",
            CompletionPercentage = 13.25m,
            Allowance = 123456.78m,
            Bonus = 654321.09m
        };
        await service.SaveAsync(item);
        Assert(item.Allowance == 123456.78m && item.Bonus == 654321.09m &&
               item.CompletionPercentage == 13.25m && item.Status == "Tùy nhập", "Manual values must stay unchanged.");
        foreach (Action<ProjectDetail> changed in new Action<ProjectDetail>[]
        {
            x => x.CompletionPercentage = 100.01m, x => x.CompletionPercentage = -1,
            x => x.Bonus = -1, x => x.Allowance = -1, x => x.Bonus = 1.001m,
            x => x.ProjectId = "", x => x.Status = " "
        })
        {
            var invalid = new ProjectDetail { ProjectId = "1", Status = "A" };
            changed(invalid);
            await Reject<ArgumentException>(() => service.SaveAsync(invalid));
        }
        Assert(dao.WriteCount == 1, "Invalid detail must not reach DAO.");
    }

    private static async Task TestTasksAsync()
    {
        var dao = new FakeProjectTaskDAO();
        var service = new ProjectTaskBUS(dao);
        ProjectTask Valid() => new()
        {
            Name = "Công việc",
            ProjectDetailId = "1",
            Status = "Tạm dừng",
            StartDate = new DateTime(2026, 11, 1),
            Deadline = new DateTime(2026, 11, 2),
            CompletedDate = new DateTime(2026, 11, 4),
            CompletionPercentage = 100,
            EstimatedHours = 1.25m
        };
        var item = Valid();
        await service.SaveAsync(item);
        foreach (Action<ProjectTask> changed in new Action<ProjectTask>[]
        {
            x => x.ProjectDetailId = "", x => x.Name = "", x => x.EstimatedHours = -1,
            x => x.EstimatedHours = 100000000m, x => x.CompletionPercentage = 101,
            x => x.CompletionPercentage = -0.01m, x => x.CompletedDate = x.StartDate.AddDays(-1),
            x => x.Deadline = x.StartDate.AddDays(-1), x => x.Priority = new string('a', 51)
        })
        {
            item = Valid(); changed(item);
            await Reject<ArgumentException>(() => service.SaveAsync(item));
        }
        Assert(dao.WriteCount == 1, "Invalid task must not reach DAO.");
    }

    private static async Task TestAssignmentsAsync()
    {
        var dao = new FakeAssignmentDAO();
        var service = new AssignmentBUS(dao);
        var item = new Assignment
        {
            TaskId = "1",
            EmployeeId = "2",
            Status = "Chờ duyệt",
            CompletionPercentage = 45.5m,
            AssignedDate = new DateTime(2026, 11, 1),
            StartDate = new DateTime(2026, 11, 2),
            Deadline = new DateTime(2026, 11, 3)
        };
        await service.SaveAsync(item);
        Assert(item.CompletedDate == null && item.Status == "Chờ duyệt" &&
               item.CompletionPercentage == 45.5m, "No automatic date/status/progress changes.");
        item.EmployeeId = "";
        await Reject<ArgumentException>(() => service.SaveAsync(item));
        item.EmployeeId = "2"; item.TaskId = "";
        await Reject<ArgumentException>(() => service.SaveAsync(item));
        item.TaskId = "1"; item.CompletionPercentage = 101;
        await Reject<ArgumentException>(() => service.SaveAsync(item));
        Assert(dao.WriteCount == 1, "Invalid assignment must not reach DAO.");
    }

    private static Task TestSearchAsync()
    {
        var projects = new ArrayList
        {
            new Project { Id = "1", Name = "Alpha", DepartmentName = "Kỹ thuật", ManagerName = "An", Status = "Doing" },
            new Project { Id = "2", Name = "Beta", Status = "Done" }
        };
        var project_service = new ProjectBUS(new FakeProjectDAO());
        Assert(project_service.Search(projects, "  ALPHA ").Count == 1, "Case insensitive and trimmed.");
        Assert(project_service.Search(projects, "").Count == 2, "Empty search must return all.");
        Assert(project_service.Search(projects, "Kỹ thuật").Count == 1, "Find department.");
        Assert(project_service.Search(projects, "missing").Count == 0 && projects.Count == 2, "Do not mutate source.");
        Assert(new ProjectDetailBUS(new FakeProjectDetailDAO()).Search(new ArrayList
        {
            new ProjectDetail { Id = "9", ProjectName = "Alpha" }
        }, "9").Count == 1, "Find detail ID.");
        Assert(new ProjectTaskBUS(new FakeProjectTaskDAO()).Search(new ArrayList
        {
            new ProjectTask { Priority = "Cao" }
        }, "cao").Count == 1, "Find task priority.");
        Assert(new AssignmentBUS(new FakeAssignmentDAO()).Search(new ArrayList
        {
            new Assignment { EmployeeName = "Nguyễn Văn An" }
        }, "VĂN AN").Count == 1, "Find employee.");
        var tasks = new ArrayList
        {
            new ProjectTask { Id = "CVIEC001", ProjectId = "DA001", ProjectName = "Triển khai" },
            new ProjectTask { Id = "CVIEC002", ProjectId = "DA001", ProjectName = "Triển khai" },
            new ProjectTask { Id = "CVIEC003", ProjectId = "DA002", ProjectName = "Triển khai" }
        };
        var task_service = new ProjectTaskBUS(new FakeProjectTaskDAO());
        Assert(task_service.Search(tasks, "  da001 ").Select(item => item.Id).SequenceEqual(new[] { "CVIEC001", "CVIEC002" }),
            "Tìm nhanh công việc theo mã dự án, không lẫn dự án trùng tên.");
        var assignments = new ArrayList(tasks.Cast<ProjectTask>().Select(item => new Assignment
        {
            Id = "PC" + item.Id[5..], TaskId = item.Id, ProjectId = item.ProjectId, ProjectName = item.ProjectName
        }).ToList());
        var assignment_service = new AssignmentBUS(new FakeAssignmentDAO());
        Assert(assignment_service.Search(assignments, "  da001 ").Select(item => item.TaskId).SequenceEqual(new[] { "CVIEC001", "CVIEC002" }),
            "Tìm nhanh phân công lấy đủ các công việc của đúng mã dự án.");
        Assert(task_service.Search(tasks, "DA999").Count == 0 && assignment_service.Search(assignments, "DA999").Count == 0,
            "Mã dự án không tồn tại không trả bản ghi khác.");
        Assert(task_service.Search(tasks, "").Count == 3 && assignment_service.Search(assignments, "").Count == 3,
            "Xóa mã dự án trả lại danh sách; tìm nhanh không thay đổi nguồn.");
        return Task.CompletedTask;
    }
}
