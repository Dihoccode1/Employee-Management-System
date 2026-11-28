using System.Collections;
using DTO.SalaryInformation;

namespace BUS.Common;

// Tìm kiếm trên ArrayList dùng chung cho các form lương.
public static class SalarySearch
{
    // TƯ DUY: Nhận danh sách và bộ lọc, trả về các dòng khớp tìm kiếm lương.
    public static List<T> Search<T>(ArrayList source, SalarySearchFilter filter,
        Func<T, string> text, Func<T, decimal> amount)
    {
        // Bước 1: Chuẩn hóa từ khóa và chuẩn bị danh sách trả về.
        string keyword = filter.Keyword.Trim();
        ArgumentNullException.ThrowIfNull(source);
        List<T> matches = new List<T>();

        // Bước 2: Chỉ xét các dòng đúng kiểu và dùng quy tắc lọc cho từng dòng.
        foreach (object? entry in source)
        {
            if (entry is T item && MatchesSalaryFilter(item, filter, keyword, text, amount))
            {
                matches.Add(item);
            }
        }

        return matches;
    }

    // TƯ DUY: Nhận một dòng dữ liệu và bộ lọc, trả về true khi dòng khớp.
    private static bool MatchesSalaryFilter<T>(T item, SalarySearchFilter filter, string keyword,
        Func<T, string> text, Func<T, decimal> amount)
    {
        // Bước 1: Tìm từ khóa trước, kể cả khi người dùng chỉ nhập điều kiện số.
        bool matchesText = text(item).Contains(keyword, StringComparison.OrdinalIgnoreCase);
        bool matches = matchesText;

        // Bước 2: Nếu có giá trị số, dùng kết quả số hoặc ghép với từ khóa.
        if (filter.Value.HasValue)
        {
            bool matchesNumber = MatchesSalaryNumber(amount(item), filter.Value.Value, filter.Comparison);
            if (keyword.Length == 0)
            {
                matches = matchesNumber;
            }
            else if (filter.Join == SalarySearchJoin.All)
            {
                matches = matchesText && matchesNumber;
            }
            else
            {
                matches = matchesText || matchesNumber;
            }
        }

        // Bước 3: Phủ định sau khi đã ghép xong các điều kiện.
        return filter.Negate ? !matches : matches;
    }

    // TƯ DUY: Nhận hai số và toán tử, trả về kết quả so sánh.
    private static bool MatchesSalaryNumber(decimal actual, decimal expected, SalarySearchOperator comparison)
    {
        // Bước 1: Chọn phép so sánh đúng với toán tử trên form.
        switch (comparison)
        {
            case SalarySearchOperator.Equal: return actual == expected;
            case SalarySearchOperator.NotEqual: return actual != expected;
            case SalarySearchOperator.Greater: return actual > expected;
            case SalarySearchOperator.GreaterOrEqual: return actual >= expected;
            case SalarySearchOperator.Less: return actual < expected;
            case SalarySearchOperator.LessOrEqual: return actual <= expected;
            default: throw new ArgumentException("Toán tử tìm kiếm không hợp lệ.");
        }
    }
}
