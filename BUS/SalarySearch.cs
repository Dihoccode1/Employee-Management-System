using System.Collections;
using DAO;

namespace BUS;

// Tìm kiếm trên ArrayList dùng chung cho các màn hình thông tin lương.
public static class SalarySearch
{
    public static List<T> Search<T>(ArrayList source, SalarySearchFilter filter,
        Func<T, string> text, Func<T, decimal> amount)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (!Enum.IsDefined(filter.Join) || !Enum.IsDefined(filter.Comparison))
            throw new ArgumentException("Cách ghép hoặc phép so sánh không hợp lệ.");
        if (filter.Value.HasValue) SalaryValidation.Number(filter.Value.Value, "Giá trị cần tìm", SalaryValidation.MaximumMoney);
        if (filter.Negate && string.IsNullOrWhiteSpace(filter.Keyword) && !filter.Value.HasValue)
            throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        string keyword = filter.Keyword.Trim();
        return source.OfType<T>().Where(item =>
        {
            bool matches_text = text(item).Contains(keyword, StringComparison.OrdinalIgnoreCase);
            if (filter.Value is not decimal value)
                return filter.Negate ? !matches_text : matches_text;

            decimal item_value = amount(item);
            bool matches_number = filter.Comparison switch
            {
                SalarySearchOperator.Grid => item_value == value,
                SalarySearchOperator.NotEqual => item_value != value,
                SalarySearchOperator.GreaterThan => item_value > value,
                SalarySearchOperator.GreaterOrEqual => item_value >= value,
                SalarySearchOperator.LessThan => item_value < value,
                SalarySearchOperator.LessOrEqual => item_value <= value,
                _ => throw new ArgumentException("Toán tử tìm kiếm không hợp lệ.")
            };
            bool matches = keyword.Length == 0 ? matches_number : filter.Join == SalarySearchJoin.All
                ? matches_text && matches_number
                : matches_text || matches_number;
            return filter.Negate ? !matches : matches;
        }).ToList();
    }
}
