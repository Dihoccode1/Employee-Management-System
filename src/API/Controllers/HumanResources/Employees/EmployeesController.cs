using API.Configuration;
using BUS.HumanResources.Employees;
using DTO.HumanResources.Employees;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.HumanResources;

// Cung cấp danh sách nhân viên qua HTTP. EmployeeService.cs đọc hồ sơ,
// còn DatabaseSettings.cs cho biết máy chủ đã có cấu hình SQL Server hay chưa.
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
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetAll(CancellationToken cancellationToken)
    {
        // Bước 1: Trả lỗi cấu hình trước khi gọi service để đọc SQL Server.
        if (!_database.IsConfigured)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Chưa cấu hình kết nối SQL Server.",
                detail: "Thiết lập HRM_CONNECTION_STRING hoặc ConnectionStrings__HumanResourceManagement trên máy chạy API.");
        }

        // Bước 2: Đọc hồ sơ và trả về HTTP 200 cùng dữ liệu.
        return Ok(await _employeeService.GetAllAsync(cancellationToken));
    }
}
