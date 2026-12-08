
using BUS;
using Microsoft.AspNetCore.Mvc;
using Web.Configuration;
using Web.Models;

namespace Web.Controllers;

[ApiController]
[Route("api/payroll")]
public sealed class PayrollController : ControllerBase
{
    private readonly BangLuongBUS _payroll_service;
    private readonly DatabaseSettings _database;

    public PayrollController(BangLuongBUS payroll_service, DatabaseSettings database)
    {
        _payroll_service = payroll_service;
        _database = database;
    }
    [HttpGet]
    public Task<IActionResult> GetAll()
    {
        return ExecuteAsync(async () => Ok(await _payroll_service.LayDanhSachAsync()));
    }

    [HttpGet("monthly-attendance")]
    public Task<IActionResult> GetMonthlyAttendance()
    {
        return ExecuteAsync(async () =>
            Ok(await _payroll_service.LayChamCongThangAsync()));
    }

    [HttpPost("preview")]
    public Task<IActionResult> Preview(PayrollRequest request)
    {
        return ExecuteAsync(async () =>
            Ok(await _payroll_service.TinhLuongAsync(request.MonthlyAttendanceId,
                request.PositionAllowance, request.Penalty, request.Status, request.PenaltyReason, request.PositionAllowanceReason, request.PenaltyRuleId)));
    }

    [HttpPost]
    public Task<IActionResult> Create(PayrollRequest request)
    {
        return ExecuteAsync(async () =>
        {
            // THÊM: gọi hàm ThemAsync của lớp BUS.
            string saved_id = await _payroll_service.ThemAsync(request.MonthlyAttendanceId,
                request.PositionAllowance, request.Penalty, request.Status, request.PenaltyReason, request.PositionAllowanceReason, request.PenaltyRuleId);
            return StatusCode(StatusCodes.Status201Created, new { id = saved_id });
        });
    }

    [HttpPut("{id}")]
    public Task<IActionResult> Edit(string id, PayrollRequest request)
    {
        return ExecuteAsync(async () =>
        {
            // SỬA: gọi hàm SuaAsync của lớp BUS.
            string saved_id = await _payroll_service.SuaAsync(id, request.MonthlyAttendanceId,
                request.PositionAllowance, request.Penalty, request.Status, request.PenaltyReason, request.PositionAllowanceReason, request.PenaltyRuleId);
            return Ok(new { id = saved_id });
        });
    }

    [HttpDelete("{id}")]
    public Task<IActionResult> Delete(string id)
    {
        return ExecuteAsync(async () =>
        {
            // XÓA: gọi hàm XoaAsync của lớp BUS.
            await _payroll_service.XoaAsync(id);
            return NoContent();
        });
    }

    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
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
