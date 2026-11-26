using API.Configuration;
using API.Models;
using BUS.SalaryInformation;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.SalaryInformation.Payroll;

[ApiController]
[Route("api/payroll")]
public sealed class PayrollController(SalaryInformationService salary_service, DatabaseSettings database) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> GetAll() => ExecuteAsync(async () => Ok(await salary_service.GetPayrollAsync()));

    [HttpGet("monthly-attendance")]
    public Task<IActionResult> GetMonthlyAttendance() => ExecuteAsync(async () =>
        Ok(await salary_service.GetMonthlyAttendanceAsync()));

    [HttpPost("preview")]
    public Task<IActionResult> Preview(PayrollRequest request) => ExecuteAsync(async () =>
        Ok(await salary_service.CalculatePayrollAsync(request.MonthlyAttendanceId,
            request.PositionAllowance, request.Penalty, request.Status)));

    [HttpPost]
    public Task<IActionResult> Create(PayrollRequest request) => ExecuteAsync(async () =>
    {
        int saved_id = await salary_service.SavePayrollAsync(0, request.MonthlyAttendanceId,
            request.PositionAllowance, request.Penalty, request.Status);
        return StatusCode(StatusCodes.Status201Created, new { id = saved_id });
    });

    [HttpPut("{id:int:min(1)}")]
    public Task<IActionResult> Update(int id, PayrollRequest request) => ExecuteAsync(async () =>
    {
        int saved_id = await salary_service.SavePayrollAsync(id, request.MonthlyAttendanceId,
            request.PositionAllowance, request.Penalty, request.Status);
        return Ok(new { id = saved_id });
    });

    [HttpDelete("{id:int:min(1)}")]
    public Task<IActionResult> Delete(int id) => ExecuteAsync(async () =>
    {
        await salary_service.DeletePayrollAsync(id);
        return NoContent();
    });

    // Controller chuyển lỗi nghiệp vụ thành HTTP. BUS tính và kiểm tra toàn bộ số tiền.
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        if (!database.IsConfigured)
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
