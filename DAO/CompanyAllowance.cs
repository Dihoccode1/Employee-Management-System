namespace DAO;

public sealed class CompanyAllowanceReport
{
    public int Month { get; init; }
    public int Year { get; init; }
    public List<CompanyAllowanceRow> Rows { get; init; } = [];
    public int NewCount => Rows.Count(row=>row.Allowance is not null && !row.IsSaved);
    public int SavedCount => Rows.Count(row=>row.IsSaved);
    public int MissingCount => Rows.Where(row=>row.MissingData).Select(row=>row.EmployeeId).Distinct().Count();
    public decimal Total => Rows.Sum(row=>row.AllowanceAmount??0);
}

public sealed class CompanyAllowanceRow
{
    public EmployeeAllowance? Allowance { get; init; }
    public bool IsSaved { get; init; }
    public bool MissingData { get; init; }
    public string EmployeeId { get; init; } = "";
    public string EmployeeName { get; init; } = "";
    public string Note { get; init; } = "";
    public string Id => Allowance is null ? "" : IsSaved ? Allowance.Id : "Chưa lưu";
    public string RuleName => Allowance?.RuleName??"";
    public string ProjectName => Allowance?.ProjectName??"";
    public decimal? AllowanceAmount => Allowance?.AllowanceAmount;
    public DateTime? StartDate => Allowance?.StartDate;
    public DateTime? EndDate => Allowance?.EndDate;
    public string PaymentStatus => Allowance?.PaymentStatus??(MissingData?"Thiếu dữ liệu":"Không phát sinh");
    public string Reason => Allowance?.Reason??Note;
}
