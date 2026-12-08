namespace DAO;

// Dữ liệu tổng hợp theo kỳ, không tạo thêm bảng SQL.
public sealed class CompanyPayrollReport
{
    public int Month { get; init; }
    public int Year { get; init; }
    public bool IsAnnual { get; init; }
    public bool IsCalculated { get; init; }
    public int? SummaryQuarter { get; init; }
    public bool IsQuarterly => SummaryQuarter is not null;
    public bool IsSummary => IsAnnual || IsQuarterly;
    public int Quarter => SummaryQuarter ?? (Month - 1) / 3 + 1;
    public List<CompanyPayrollRow> Rows { get; init; } = [];
    public decimal TotalNetSalary => Rows.Sum(row => row.NetSalary ?? 0);
    public int NewCount => Rows.Count(row => row.Payroll is not null && !row.IsSaved);
    public int SavedCount => Rows.Count(row => row.IsSaved);
    public int UnsavedCount => Rows.Count(row => !row.IsSaved);
    public int MissingCount => Rows.Count(row => row.Payroll is null);
}

public sealed class CompanyPayrollRow
{
    public Payroll? Payroll { get; init; }
    public AnnualPayrollSummary? AnnualSummary { get; init; }
    public int? SummaryQuarter { get; init; }
    public bool IsAnnual => SalaryMonth==0 && SummaryQuarter is null;
    public bool IsSummary => SalaryMonth==0;
    public int MonthCount => AnnualSummary?.MonthCount??0;
    public bool IsSaved { get; init; }
    public bool MissingMonthlyAttendance { get; init; }
    public string PreviewId { get; set; } = "";
    public string Id => IsSummary ? "" : IsSaved ? Payroll!.Id : PreviewId.Length>0 ? PreviewId : Payroll is null ? "" : "Chưa lưu";
    public string EmployeeId { get; init; } = "";
    public string EmployeeName { get; init; } = "";
    public string DepartmentName { get; init; } = "";
    public string Projects { get; init; } = "";
    public string Note { get; init; } = "";
    public int SalaryMonth { get; init; }
    public int SalaryYear { get; init; }
    public int SalaryQuarter => SummaryQuarter ?? (SalaryMonth - 1) / 3 + 1;
    public decimal? WorkDays => AnnualSummary?.WorkDays??Payroll?.WorkDays;
    public decimal? BaseSalary => AnnualSummary?.AttendanceSalary??Payroll?.BaseSalary;
    public decimal? HolidayBonus => AnnualSummary?.HolidayBonus??Payroll?.HolidayBonus;
    public decimal? ProjectBonus => AnnualSummary?.ProjectBonus??Payroll?.ProjectBonus;
    public decimal? SeniorityAllowance => AnnualSummary?.SeniorityAllowance??Payroll?.SeniorityAllowance;
    public decimal? ProjectAllowance => AnnualSummary?.ProjectAllowance??Payroll?.ProjectAllowance;
    public decimal? PositionAllowance => AnnualSummary?.PositionAllowance??Payroll?.PositionAllowance;
    public decimal? Penalty => AnnualSummary?.Penalty??Payroll?.Penalty;
    public decimal? NetSalary => AnnualSummary?.NetSalary??Payroll?.NetSalary;
    public string Status => AnnualSummary is {} annual
        ? annual.MonthlyPayrolls.All(item=>item.Status.Trim().Equals("Đã chi trả",StringComparison.OrdinalIgnoreCase))?"Đã chi trả":"Có kỳ chưa/chờ chi trả"
        : Payroll?.Status ?? (IsSummary?"Chưa có lương tháng":MissingMonthlyAttendance?"Chưa có công tháng":"Chưa tính được");
    public List<EmployeeAllowance> NewAllowances { get; init; } = [];
    public List<EmployeeReward> NewRewards { get; init; } = [];
}

public sealed record EmployeeProjectPeriod(string EmployeeId, string ProjectId, string ProjectName,
    DateTime JoinedDate, DateTime StartDate, DateTime? EndDate, string Status);

public sealed class CompanyPayrollInputs
{
    public string NextPayrollId { get; init; } = "";
    public List<Employee> Employees { get; init; } = [];
    public List<Position> Positions { get; init; } = [];
    public List<MonthlyAttendance> Attendance { get; init; } = [];
    public List<Payroll> SavedPayrolls { get; init; } = [];
    public List<EmployeeAllowance> Allowances { get; init; } = [];
    public List<EmployeeReward> Rewards { get; init; } = [];
    public List<SeniorityAllowanceRule> AllowanceRules { get; init; } = [];
    public List<RewardRule> RewardRules { get; init; } = [];
    public List<EmployeeProjectPeriod> Projects { get; init; } = [];
}
