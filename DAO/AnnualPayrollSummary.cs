namespace DAO;

public sealed record AnnualPayrollSummary
{
    public string EmployeeId {get;init;}="";
    public string EmployeeName {get;init;}="";
    public int Year {get;init;}
    public int? Quarter {get;init;}
    public int FirstMonth => Quarter is int quarter ? (quarter-1)*3+1 : 1;
    public int ExpectedMonthCount => Quarter is null ? 12 : 3;
    public string PeriodLabel => Quarter is int quarter ? $"Quý {quarter}/{Year}" : $"Năm {Year}";
    public string PeriodUnit => Quarter is null ? "năm" : "quý";
    public IReadOnlyList<Payroll> MonthlyPayrolls {get;init;}=[];
    public int MonthCount=>MonthlyPayrolls.Count;
    public decimal WorkDays {get;init;}
    public decimal AttendanceSalary {get;init;}
    public decimal HolidayBonus {get;init;}
    public decimal ProjectBonus {get;init;}
    public decimal PositionAllowance {get;init;}
    public decimal SeniorityAllowance {get;init;}
    public decimal ProjectAllowance {get;init;}
    public decimal Penalty {get;init;}
    public decimal NetSalary {get;init;}
    public decimal PaidAmount {get;init;}
    public decimal PendingAmount {get;init;}
    public decimal OtherStatusAmount {get;init;}
    public decimal TotalIncome=>NetSalary+Penalty;
}
