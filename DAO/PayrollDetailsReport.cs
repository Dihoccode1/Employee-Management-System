namespace DAO;

// Nội dung đang xem trong cửa sổ chi tiết, dùng chung cho PDF và Excel.
public sealed class PayrollDetailsReport
{
    public Payroll Payroll { get; init; } = new();
    public AnnualPayrollSummary? AnnualSummary {get;init;}
    public string SourceNote { get; set; } = "";
    public List<PayrollReportRow> Components { get; } = [];
    public IReadOnlyList<SalaryComponentExplanation> Sources { get; init; } = [];
}

public sealed record PayrollReportRow(string ComponentName, string Content, decimal Amount, bool IsTotal = false);
