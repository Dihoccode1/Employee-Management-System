using System.ComponentModel.DataAnnotations;

namespace Web.Models;

// Mang kỳ chấm công, phụ cấp, tiền phạt và trạng thái từ yêu cầu HTTP đến PayrollController.cs.
public sealed record PayrollRequest
{
    [Required, StringLength(25), RegularExpression(@"^CCT[0-9]+$")]
    public string MonthlyAttendanceId { get; init; } = string.Empty;

    public decimal PositionAllowance { get; init; }
    public decimal Penalty { get; init; }

    [Required, StringLength(50)]
    public string Status { get; init; } = "Chờ chi trả";
}
