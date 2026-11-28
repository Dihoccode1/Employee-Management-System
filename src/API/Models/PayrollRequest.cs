using System.ComponentModel.DataAnnotations;

namespace API.Models;

// Mang kỳ chấm công, phụ cấp, tiền phạt và trạng thái từ yêu cầu HTTP đến PayrollController.cs.
public sealed record PayrollRequest
{
    [Range(1, int.MaxValue)]
    public int MonthlyAttendanceId { get; init; }

    public decimal PositionAllowance { get; init; }
    public decimal Penalty { get; init; }

    [Required, StringLength(50)]
    public string Status { get; init; } = "Chờ chi trả";
}
