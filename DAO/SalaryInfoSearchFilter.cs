namespace DAO;

public enum SalaryFilterFieldType { Text, Items, NumberRange, DateRange, Month, Year }

public sealed record SalaryFilterField(string Id,string Label,SalaryFilterFieldType Type,string Example="",string? DisplayName=null,decimal Maximum=9999999999999999.99m);

public sealed record SalaryFilterCondition
{
    public string Field {get;init;}="";
    public string Text {get;init;}="";
    public decimal? From {get;init;}
    public decimal? To {get;init;}
    public DateTime? FromDate {get;init;}
    public DateTime? ToDate {get;init;}
}

public sealed record SalaryInfoSearchFilter
{
    public IReadOnlyList<SalaryFilterCondition> Conditions {get;init;}=[];
    public bool MatchAny {get;init;}
    public bool Negate {get;init;}
}
