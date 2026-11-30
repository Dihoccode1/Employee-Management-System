namespace BUS.ProjectManagement;

// Gom các luật kiểm tra dữ liệu dự án.
internal static class ProjectValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;

    // Bắt buộc có nội dung, không dài quá giới hạn.
    public static string RequiredText(string? value, string label, int maximumLength)
    {
        string text = CleanText(value);

        if (text.Length == 0)
            throw new ArgumentException($"Vui lòng nhập {label}.");

        if (text.Length > maximumLength)
            throw new ArgumentException($"{label} không được quá {maximumLength} ký tự.");

        return text;
    }

    // Cho phép để trống, nhưng vẫn giới hạn độ dài.
    public static string OptionalText(string? value, string label, int maximumLength)
    {
        string text = CleanText(value);

        if (text.Length > maximumLength)
            throw new ArgumentException($"{label} không được quá {maximumLength} ký tự.");

        return text;
    }

    // ID cần chọn phải lớn hơn 0.
    public static void PositiveId(int id, string label)
    {
        if (id <= 0)
            throw new ArgumentException($"Vui lòng chọn {label}.");
    }

    // ID bản ghi được phép là 0 (bản ghi mới), không được âm.
    public static void RecordId(int id)
    {
        if (id < 0)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    // Số phải nằm trong khoảng cho phép và có tối đa 2 chữ số lẻ.
    public static void Number(decimal value, string label, decimal maximum)
    {
        if (value < 0 || value > maximum)
            throw new ArgumentException($"{label} phải từ 0 đến {maximum:N2}.");

        if (decimal.Round(value, 2) != value)
            throw new ArgumentException($"{label} chỉ được có tối đa 2 chữ số thập phân.");
    }

    // Hạn và ngày hoàn thành không được trước ngày bắt đầu.
    public static void Dates(DateTime startDate, DateTime deadline, DateTime? completedDate)
    {
        if (deadline.Date < startDate.Date)
            throw new ArgumentException("Hạn hoàn thành không được trước ngày bắt đầu.");

        if (completedDate.HasValue && completedDate.Value.Date < startDate.Date)
            throw new ArgumentException("Ngày hoàn thành không được trước ngày bắt đầu.");

        // Ngày hoàn thành sau hạn vẫn hợp lệ, vì dự án có thể trễ.
    }

    // Null thành chuỗi rỗng; bỏ khoảng trắng ở hai đầu.
    private static string CleanText(string? value)
    {
        return (value ?? string.Empty).Trim();
    }
}
