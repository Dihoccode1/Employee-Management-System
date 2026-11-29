using API.Configuration;
using API.Models;
using BUS.HumanResources.Employees;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.HumanResources;

// Cung cấp các trường cần thiết cho danh bạ; không trả lương hoặc thông tin liên lạc cá nhân.
[ApiController]
[Route("api/employees")]
public sealed class EmployeesController : ControllerBase
{
    private readonly EmployeeService _employeeService;
    private readonly DatabaseSettings _database;

    // TƯ DUY: Nhận dịch vụ nhân viên và cấu hình để khởi tạo controller.
    public EmployeesController(EmployeeService employeeService, DatabaseSettings database)
    {
        // Bước 1: Giữ các đối tượng cần có để xử lý yêu cầu đọc.
        _employeeService = employeeService;
        _database = database;
    }

    // TƯ DUY: Nhận yêu cầu hủy, trả về danh sách hoặc lỗi HTTP 503 nếu thiếu cấu hình.
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDirectoryItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<EmployeeDirectoryItem>>> GetAll(CancellationToken cancellationToken)
    {
        // Bước 1: Trả lỗi cấu hình trước khi gọi service để đọc SQL Server.
        if (!_database.IsConfigured)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Chưa cấu hình kết nối SQL Server.",
                detail: "Thiết lập HRM_CONNECTION_STRING hoặc ConnectionStrings__HumanResourceManagement trên máy chạy API.");
        }

        // Bước 2: Chuyển hồ sơ nội bộ sang kiểu danh bạ chỉ có các trường cần thiết.
        var employees = await _employeeService.GetAllAsync(cancellationToken);
        var directory = employees.Select(employee => new EmployeeDirectoryItem(
            employee.EmployeeCode,
            employee.FullName,
            employee.DepartmentName,
            employee.PositionName,
            employee.HireDate,
            employee.Status,
            employee.IsActive)).ToList();

        return Ok(directory);
    }
}
