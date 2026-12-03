namespace BUS;

// Kiểm tra dữ liệu dùng chung; không truy cập cơ sở dữ liệu.
internal static class SalaryValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;

    public static (DateTime StartDate, DateTime EndDate) MonthRange(int month, int year)
    {
        if (month is < 1 or > 12 || year is < 1753 or > 9999)
            throw new ArgumentException("Kỳ phải có tháng từ 1 đến 12 và năm từ 1753 đến 9999.");
        return (new DateTime(year, month, 1), new DateTime(year, month, DateTime.DaysInMonth(year, month)));
    }

    public static string PositiveId(string id, string field) =>
        !string.IsNullOrWhiteSpace(id) ? id : throw new ArgumentException($"Hãy chọn {field}.");

    public static void RecordId(string id)
    {
        if (id is null)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    public static string CleanText(string value, string field, int length, bool required = false)
    {
        string clean = value.Trim();
        if (clean.Length > length || (required && clean.Length == 0))
            throw new ArgumentException($"{field} phải hợp lệ và có tối đa {length} ký tự.");
        return clean;
    }

    public static void Number(decimal value, string field, decimal maximum)
    {
        if (value < 0 || value > maximum || Round(value) != value)
            throw new ArgumentException($"{field} phải từ 0 đến {maximum:N2}, tối đa hai chữ số thập phân.");
    }

    public static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
