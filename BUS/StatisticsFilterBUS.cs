using DAO;

namespace BUS;

// Lọc bản ghi nguồn trước khi tổng hợp, dùng cùng phạm vi cho số năm và số trong kỳ.
public static class StatisticsFilterBUS
{
    public static void Validate(ProjectStatisticsDashboardFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.AmountFrom < 0 || filter.AmountTo < 0)
            throw new ArgumentException("Cận lọc phải là số không âm.");
        if (filter.AmountFrom > filter.AmountTo)
            throw new ArgumentException("Giá trị từ không được lớn hơn giá trị đến.");
    }

    private static bool Matches(string? value, string filter) => string.IsNullOrWhiteSpace(filter)
        || string.Equals(value?.Trim(), filter.Trim(), StringComparison.OrdinalIgnoreCase);
    private static bool InRange(decimal value, ProjectStatisticsDashboardFilter filter) =>
        (!filter.AmountFrom.HasValue || value >= filter.AmountFrom) && (!filter.AmountTo.HasValue || value <= filter.AmountTo);

    public static List<Project> Projects(IReadOnlyList<Project> projects, ProjectStatisticsDashboardFilter filter)
    {
        Validate(filter);
        return projects.Where(item => Matches(item.DepartmentId, filter.DepartmentId)
            && Matches(item.ManagerId, filter.ManagerId) && Matches(item.Status, filter.Status) && InRange(item.Budget, filter)).ToList();
    }

    public static StatisticsSourceData Apply(string type, StatisticsSourceData source, ProjectStatisticsDashboardFilter filter)
    {
        Validate(filter);
        var employees = source.Employees.ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
        bool EmployeeMatches(string id) => Matches(id, filter.EmployeeId)
            && (string.IsNullOrWhiteSpace(filter.DepartmentId)
                || employees.TryGetValue(id, out var employee) && Matches(employee.DepartmentId, filter.DepartmentId));
        return type switch
        {
            "PAYROLL" or "PAYROLL_DEPARTMENT" => new StatisticsSourceData
            {
                Employees = source.Employees,
                Payroll = source.Payroll.Where(item => EmployeeMatches(item.EmployeeId) && Matches(item.Status, filter.Status)
                    && (!filter.HasPenalty.HasValue || (item.Penalty > 0) == filter.HasPenalty)
                    && InRange(item.NetSalary, filter)).ToList()
            },
            "EMPLOYEES" => new StatisticsSourceData
            {
                Employees = source.Employees.Where(item => Matches(item.DepartmentId, filter.DepartmentId)
                    && Matches(item.PositionId, filter.PositionId)
                    && (!filter.IsActive.HasValue || item.IsActive == filter.IsActive)).ToList()
            },
            "ATTENDANCE" => new StatisticsSourceData
            {
                Employees = source.Employees,
                Attendance = source.Attendance.Where(item => EmployeeMatches(item.EmployeeId)
                    && (!filter.HasOvertime.HasValue || (item.OvertimeHours > 0) == filter.HasOvertime)
                    && InRange(item.ActualWorkDays, filter)).ToList()
            },
            _ => throw new ArgumentException("Loại thống kê không hợp lệ.")
        };
    }

    private static List<LookupItem> Choices(IEnumerable<(string? Id, string Name)> values) => values
        .Where(item => !string.IsNullOrWhiteSpace(item.Id)).GroupBy(item => item.Id!, StringComparer.OrdinalIgnoreCase)
        .Select(group => new LookupItem { Id = group.Key, Name = $"{group.Key} - {group.First().Name}" })
        .OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase).ToList();

    public static StatisticsFilterOptions Options(StatisticsSourceData source) => new()
    {
        Departments = Choices(source.Employees.Select(item => (item.DepartmentId, item.DepartmentName))),
        Positions = Choices(source.Employees.Select(item => (item.PositionId, item.PositionName))),
        Employees = Choices(source.Employees.Select(item => ((string?)item.Id, item.FullName))),
        Statuses = source.Payroll.Select(item => item.Status.Trim()).Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList()
    };

    public static StatisticsFilterOptions Options(IReadOnlyList<Project> projects) => new()
    {
        Departments = Choices(projects.Select(item => ((string?)item.DepartmentId, item.DepartmentName))),
        Managers = Choices(projects.Select(item => ((string?)item.ManagerId, item.ManagerName))),
        Statuses = projects.Select(item => item.Status.Trim()).Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList()
    };
}
