using BUS.HumanResources.Employees;
using DTO.HumanResources.Employees;
using Microsoft.AspNetCore.Mvc.RazorPages;
using API.Configuration;

namespace API.Pages;

// Tải nhân viên từ EmployeeService rồi lọc theo thông tin công khai của danh bạ.
public sealed class IndexModel : PageModel
{
    private readonly EmployeeService _employeeService;
    private readonly DatabaseSettings _database;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        EmployeeService employeeService,
        DatabaseSettings database,
        ILogger<IndexModel> logger)
    {
        _employeeService = employeeService;
        _database = database;
        _logger = logger;
    }

    public string SearchText { get; private set; } = string.Empty;
    public string StatusFilter { get; private set; } = "active";
    public string DepartmentFilter { get; private set; } = string.Empty;
    public string? ErrorMessage { get; private set; }
    public bool IsLoaded { get; private set; }
    public int TotalCount { get; private set; }
    public int ActiveCount { get; private set; }
    public int DepartmentCount { get; private set; }
    public List<DepartmentOption> Departments { get; private set; } = [];
    public List<EmployeeDto> Employees { get; private set; } = [];

    // Đọc danh bạ và áp dụng bộ lọc được gửi từ biểu mẫu tìm kiếm.
    public async Task OnGetAsync(
        string? q,
        string? status,
        string? department,
        CancellationToken cancellationToken)
    {
        SearchText = q?.Trim() ?? string.Empty;
        StatusFilter = NormalizeStatus(status);
        DepartmentFilter = department?.Trim() ?? string.Empty;

        if (!_database.IsConfigured)
        {
            ErrorMessage = "Chưa cấu hình kết nối cơ sở dữ liệu. Hãy thiết lập HRM_CONNECTION_STRING rồi tải lại trang.";
            return;
        }

        try
        {
            List<EmployeeDto> allEmployees = await _employeeService.GetAllAsync(cancellationToken);
            IsLoaded = true;
            TotalCount = allEmployees.Count;
            ActiveCount = allEmployees.Count(employee => employee.IsActive);

            Departments = allEmployees
                .GroupBy(employee => new { employee.DepartmentId, employee.DepartmentName })
                .Select(group => new DepartmentOption(
                    group.Key.DepartmentId,
                    string.IsNullOrWhiteSpace(group.Key.DepartmentName)
                        ? "Chưa phân công"
                        : group.Key.DepartmentName))
                .OrderBy(option => option.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            DepartmentCount = Departments.Count(option => option.Id.HasValue);

            if (!Departments.Any(option => option.Value == DepartmentFilter))
            {
                DepartmentFilter = string.Empty;
            }

            IEnumerable<EmployeeDto> filteredEmployees = allEmployees;

            if (StatusFilter == "active")
            {
                filteredEmployees = filteredEmployees.Where(employee => employee.IsActive);
            }
            else if (StatusFilter == "inactive")
            {
                filteredEmployees = filteredEmployees.Where(employee => !employee.IsActive);
            }

            if (DepartmentFilter == "none")
            {
                filteredEmployees = filteredEmployees.Where(employee => !employee.DepartmentId.HasValue);
            }
            else if (int.TryParse(DepartmentFilter, out int departmentId))
            {
                filteredEmployees = filteredEmployees.Where(employee => employee.DepartmentId == departmentId);
            }

            if (SearchText.Length > 0)
            {
                filteredEmployees = filteredEmployees.Where(employee =>
                    Contains(employee.EmployeeCode, SearchText)
                    || Contains(employee.FullName, SearchText)
                    || Contains(employee.DepartmentName, SearchText)
                    || Contains(employee.PositionName, SearchText));
            }

            Employees = filteredEmployees
                .OrderBy(employee => employee.DepartmentName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(employee => employee.FullName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Không thể tải danh bạ nhân viên từ SQL Server.");
            ErrorMessage = "Không thể tải danh bạ. Hãy kiểm tra SQL Server và chuỗi kết nối, sau đó thử lại.";
        }
    }

    private static string NormalizeStatus(string? status)
    {
        return status?.Trim().ToLowerInvariant() switch
        {
            "all" => "all",
            "inactive" => "inactive",
            _ => "active"
        };
    }

    private static bool Contains(string? value, string searchText)
    {
        return value?.Contains(searchText, StringComparison.CurrentCultureIgnoreCase) == true;
    }

    public sealed record DepartmentOption(int? Id, string Name)
    {
        public string Value => Id?.ToString() ?? "none";
    }
}
