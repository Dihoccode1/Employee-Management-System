namespace BUS;

// Các kiểm tra chung; không tự tính tiền, tiến độ hoặc trạng thái.
internal static class ProjectValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;

    public static string RequiredText(string? value, string label, int maximum_length)
    {
        string text = (value ?? "").Trim();
        if (text.Length == 0)
            throw new ArgumentException($"Vui lòng nhập {label}.");
        if (text.Length > maximum_length)
            throw new ArgumentException($"{label} không được quá {maximum_length} ký tự.");
        return text;
    }

    public static string OptionalText(string? value, string label, int maximum_length)
    {
        string text = (value ?? "").Trim();
        if (text.Length > maximum_length)
            throw new ArgumentException($"{label} không được quá {maximum_length} ký tự.");
        return text;
    }

    public static void PositiveId(string id, string label)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException($"Vui lòng chọn {label}.");
    }

    public static void RecordId(string id)
    {
        if (id is null)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    public static void Number(decimal value, string label, decimal maximum)
    {
        if (value < 0 || value > maximum)
            throw new ArgumentException($"{label} phải từ 0 đến {maximum:N2}.");
        if (decimal.Round(value, 2) != value)
            throw new ArgumentException($"{label} chỉ được có tối đa 2 chữ số thập phân.");
    }

    public static void Dates(DateTime start_date, DateTime deadline, DateTime? completed_date)
    {
        if (deadline.Date < start_date.Date)
            throw new ArgumentException("Hạn hoàn thành không được trước ngày bắt đầu.");
        if (completed_date.HasValue && completed_date.Value.Date < start_date.Date)
            throw new ArgumentException("Ngày hoàn thành không được trước ngày bắt đầu.");
        // Cho phép hoàn thành sau hạn để lưu đúng thực tế.
    }
}
