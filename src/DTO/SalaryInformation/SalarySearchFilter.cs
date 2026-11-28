namespace DTO.SalaryInformation;

// Liệt kê cách ghép từ khóa với điều kiện số trong SalarySearchForm.cs.
public enum SalarySearchJoin { All, Any }
// Liệt kê các phép so sánh số mà SalaryInformationService.cs áp dụng.
public enum SalarySearchOperator { Equal, NotEqual, Greater, GreaterOrEqual, Less, LessOrEqual }

// Mang bộ lọc từ SalarySearchForm.cs sang SalaryInformationService.cs.
public sealed record SalarySearchFilter(
    string Keyword,
    SalarySearchJoin Join,
    bool Negate,
    SalarySearchOperator Comparison,
    decimal? Value);
