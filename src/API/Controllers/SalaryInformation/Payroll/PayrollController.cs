using API.Configuration;
using API.Models;
using BUS.SalaryInformation;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.SalaryInformation.Payroll;

// Nhận yêu cầu bảng lương qua HTTP và chuyển cho SalaryInformationService.cs.
[ApiController]
[Route("api/payroll")]
public sealed class PayrollController : ControllerBase
{
    private readonly SalaryInformationService _salaryService;
    private readonly DatabaseSettings _database;

    // TƯ DUY: Nhận service lương và cấu hình SQL để khởi tạo controller.
    public PayrollController(SalaryInformationService salary_service, DatabaseSettings database)
    {
        // Bước 1: Giữ các phụ thuộc dùng khi đọc, tính hoặc ghi bảng lương.
        _salaryService = salary_service;
        _database = database;
    }
    // TƯ DUY: Trả về các bảng lương qua HTTP.
    [HttpGet]
    public Task<IActionResult> GetAll()
    {
        // Bước 1: Chỉ đọc dữ liệu khi đã cấu hình SQL Server.
        return ExecuteAsync(async () => Ok(await _salaryService.GetPayrollAsync()));
    }

    // TƯ DUY: Trả về các kỳ chấm công có thể dùng để tính lương.
    [HttpGet("monthly-attendance")]
    public Task<IActionResult> GetMonthlyAttendance()
    {
        // Bước 1: Gọi service để lấy dữ liệu lựa chọn.
        return ExecuteAsync(async () =>
            Ok(await _salaryService.GetMonthlyAttendanceAsync()));
    }

    // TƯ DUY: Nhận dữ liệu tính lương và trả về kết quả xem trước.
    [HttpPost("preview")]
    public Task<IActionResult> Preview(PayrollRequest request)
    {
        // Bước 1: Chuyển dữ liệu kỳ và khoản nhập sang service để tính.
        return ExecuteAsync(async () =>
            Ok(await _salaryService.CalculatePayrollAsync(request.MonthlyAttendanceId,
                request.PositionAllowance, request.Penalty, request.Status)));
    }

    // TƯ DUY: Nhận dữ liệu kỳ lương mới và trả về HTTP 201 cùng Id.
    [HttpPost]
    public Task<IActionResult> Create(PayrollRequest request)
    {
        // Bước 1: Lưu với Id bằng 0 để tạo bản ghi mới.
        return ExecuteAsync(async () =>
        {
            int saved_id = await _salaryService.SavePayrollAsync(0, request.MonthlyAttendanceId,
                request.PositionAllowance, request.Penalty, request.Status);
            return StatusCode(StatusCodes.Status201Created, new { id = saved_id });
        });
    }

    // TƯ DUY: Nhận Id và dữ liệu sửa, trả về Id của kỳ lương đã lưu.
    [HttpPut("{id:int:min(1)}")]
    public Task<IActionResult> Update(int id, PayrollRequest request)
    {
        // Bước 1: Chuyển cùng Id trên đường dẫn cho service.
        return ExecuteAsync(async () =>
        {
            int saved_id = await _salaryService.SavePayrollAsync(id, request.MonthlyAttendanceId,
                request.PositionAllowance, request.Penalty, request.Status);
            return Ok(new { id = saved_id });
        });
    }

    // TƯ DUY: Nhận Id để xóa bảng lương rồi trả về HTTP 204.
    [HttpDelete("{id:int:min(1)}")]
    public Task<IActionResult> Delete(int id)
    {
        // Bước 1: Gọi nghiệp vụ xóa trước khi kết thúc yêu cầu.
        return ExecuteAsync(async () =>
        {
            await _salaryService.DeletePayrollAsync(id);
            return NoContent();
        });
    }

    // Controller chuyển lỗi nghiệp vụ thành HTTP. BUS tính và kiểm tra toàn bộ số tiền.
    // TƯ DUY: Nhận thao tác API, trả về kết quả hoặc lỗi HTTP tương ứng.
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        // Bước 1: Kiểm tra cấu hình trước rồi chuyển lỗi nghiệp vụ thành mã HTTP.
        if (!_database.IsConfigured)
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Chưa cấu hình kết nối SQL Server.",
                detail: "Thiết lập HRM_CONNECTION_STRING trên máy chạy API.");

        try
        {
            return await action();
        }
        catch (ArgumentException exception)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: exception.Message);
        }
    }
}
