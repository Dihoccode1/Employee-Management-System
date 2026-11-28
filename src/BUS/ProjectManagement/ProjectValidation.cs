namespace BUS.ProjectManagement;

// Các kiểm tra chung; không tự tính tiền, tiến độ hoặc trạng thái.
// Cung cấp quy tắc kiểm tra nhập liệu dùng chung cho các service nhóm dự án.
internal static class ProjectValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;

    // TƯ DUY: Nhận chuỗi, tên trường và độ dài, trả về nội dung đã kiểm tra.
    public static string RequiredText(string? value, string label, int maximumLength)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu trước khi kiểm tra quy tắc nhập liệu.
        string text = (value ?? "").Trim();
        if (text.Length == 0)
            throw new ArgumentException($"Vui lòng nhập {label}.");
        if (text.Length > maximumLength)
            throw new ArgumentException($"{label} không được quá {maximumLength} ký tự.");
        return text;
    }

    // TƯ DUY: Nhận chuỗi, tên trường và độ dài, trả về nội dung đã kiểm tra.
    public static string OptionalText(string? value, string label, int maximumLength)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu trước khi kiểm tra quy tắc nhập liệu.
        string text = (value ?? "").Trim();
        if (text.Length > maximumLength)
            throw new ArgumentException($"{label} không được quá {maximumLength} ký tự.");
        return text;
    }

    // TƯ DUY: Nhận mã bản ghi và báo lỗi nếu không thuộc phạm vi được phép.
    public static void PositiveId(int id, string label)
    {
        // Bước 1: Kiểm tra mã trước khi đối chiếu hoặc ghi cơ sở dữ liệu.
        if (id <= 0)
            throw new ArgumentException($"Vui lòng chọn {label}.");
    }

    // TƯ DUY: Nhận mã bản ghi và báo lỗi nếu không thuộc phạm vi được phép.
    public static void RecordId(int id)
    {
        // Bước 1: Kiểm tra mã trước khi đối chiếu hoặc ghi cơ sở dữ liệu.
        if (id < 0)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    // TƯ DUY: Nhận số, tên trường và mức tối đa để kiểm tra giới hạn.
    public static void Number(decimal value, string label, decimal maximum)
    {
        // Bước 1: Kiểm tra phạm vi và độ chính xác cho phép.
        if (value < 0 || value > maximum)
            throw new ArgumentException($"{label} phải từ 0 đến {maximum:N2}.");
        if (decimal.Round(value, 2) != value)
            throw new ArgumentException($"{label} chỉ được có tối đa 2 chữ số thập phân.");
    }

    // TƯ DUY: Nhận ngày bắt đầu, hạn và ngày hoàn thành để kiểm tra thứ tự.
    public static void Dates(DateTime startDate, DateTime deadline, DateTime? completedDate)
    {
        // Bước 1: So sánh mốc thời gian theo quy tắc nghiệp vụ dự án.
        if (deadline.Date < startDate.Date)
            throw new ArgumentException("Hạn hoàn thành không được trước ngày bắt đầu.");
        if (completedDate.HasValue && completedDate.Value.Date < startDate.Date)
            throw new ArgumentException("Ngày hoàn thành không được trước ngày bắt đầu.");
        // Cho phép hoàn thành sau hạn để lưu đúng thực tế.
    }
}
