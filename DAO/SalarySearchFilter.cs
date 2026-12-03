namespace DAO;

// Liệt kê cách ghép từ khóa với điều kiện số trong ManHinhTimKiemLuong.cs.
public enum SalarySearchJoin { All, Any }
// Liệt kê các phép so sánh số mà TimKiemLuong.cs áp dụng.
public enum SalarySearchOperator { Grid, NotEqual, GreaterThan, GreaterOrEqual, LessThan, LessOrEqual }

// Mang bộ lọc từ ManHinhTimKiemLuong.cs sang TimKiemLuong.cs.
public sealed record SalarySearchFilter(
    string Keyword,
    SalarySearchJoin Join,
    bool Negate,
    SalarySearchOperator Comparison,
    decimal? Value);
