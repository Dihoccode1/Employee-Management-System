namespace DAO;

// Chỉ giữ thông tin dùng để giải thích phép tính; không sao chép dữ liệu liên hệ cá nhân.
public sealed class PayrollEmployeeProfile
{
    public bool IsActive { get; init; } = true;
    public string EmployeeId { get; init; } = "";
    public string EmployeeName { get; init; } = "";
    public DateTime HireDate { get; init; }
    public string PositionId { get; init; } = "";
    public string PositionName { get; init; } = "";
    public decimal BaseSalary { get; init; }
    public decimal StandardPositionAllowance { get; init; }
}

public sealed class PayrollSourceDetails
{
    public PayrollEmployeeProfile EmployeeProfile { get; init; } = new();
    public MonthlyAttendance? MonthlyAttendance { get; init; }
    public List<EmployeeAllowance> Allowance { get; init; } = [];
    public List<EmployeeReward> Rewards { get; init; } = [];
    public PenaltyRule? PenaltyRule { get; init; }
}

public sealed class SalaryComponentExplanation
{
    public string Property { get; set; } = "";
    public string Title { get; init; } = "";
    public string Explanation { get; set; } = "";
    public string SourceNote { get; set; } = "";
    public string PeriodNotice { get; set; } = "";
    public string Unit { get; init; } = "đ";
    public decimal SavedAmount { get; init; }
    public decimal? SourceTotal { get; set; }
    public bool HasSavedSource { get; init; }
    public List<string> Columns { get; init; } = [];
    public List<object?[]> Rows { get; init; } = [];
}
