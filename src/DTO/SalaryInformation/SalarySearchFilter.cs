namespace DTO.SalaryInformation;

public enum SalarySearchJoin { All, Any }
public enum SalarySearchOperator { Equal, NotEqual, Greater, GreaterOrEqual, Less, LessOrEqual }

public sealed record SalarySearchFilter(
    string Keyword,
    SalarySearchJoin Join,
    bool Negate,
    SalarySearchOperator Comparison,
    decimal? Value);
