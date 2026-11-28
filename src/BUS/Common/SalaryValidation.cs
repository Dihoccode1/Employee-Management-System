

namespace BUS.Common;

// Kiểm tra dữ liệu dùng chung cho các BUS lương; không truy cập SQL.
internal static class SalaryValidation
{
    public const decimal MaximumMoney = 9999999999999999.99m;

    // TƯ DUY: Nhận tháng và năm, trả về hai ngày đầu và cuối tháng.
    public static (DateTime StartDate, DateTime EndDate) MonthRange(int month, int year)
    {
        // Bước 1: Kiểm tra phạm vi SQL Server hỗ trợ rồi lập khoảng ngày.
        if (month < 1 || month > 12 || year < 1753 || year > 9999)
            throw new ArgumentException("Kỳ phải có tháng từ 1 đến 12 và năm từ 1753 đến 9999.");
        return (new DateTime(year, month, 1), new DateTime(year, month, DateTime.DaysInMonth(year, month)));
    }

    // TƯ DUY: Nhận Id và tên trường, trả về Id đã kiểm tra.
    public static int PositiveId(int id, string field)
    {
        // Bước 1: Giá trị dương xác định một bản ghi đã có.
        if (id <= 0)
        {
            throw new ArgumentException($"Hãy chọn {field}.");
        }
        return id;
    }

    // TƯ DUY: Nhận Id và báo lỗi nếu Id âm.
    public static void RecordId(int id)
    {
        // Bước 1: Giữ Id bằng 0 cho thao tác thêm mới.
        if (id < 0)
            throw new ArgumentException("Mã bản ghi không hợp lệ.");
    }

    // TƯ DUY: Nhận nội dung, tên trường và giới hạn, trả về chuỗi đã kiểm tra.
    public static string CleanText(string value, string field, int length, bool required = false)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu trước khi kiểm tra độ dài.
        string clean = value.Trim();
        if (clean.Length > length || (required && clean.Length == 0))
            throw new ArgumentException($"{field} phải hợp lệ và có tối đa {length} ký tự.");
        return clean;
    }

    // TƯ DUY: Nhận số tiền hoặc công và báo lỗi nếu vượt giới hạn.
    public static void Number(decimal value, string field, decimal maximum)
    {
        // Bước 1: Kiểm tra phạm vi và số chữ số thập phân.
        if (value < 0 || value > maximum || Round(value) != value)
            throw new ArgumentException($"{field} phải từ 0 đến {maximum:N2}, tối đa hai chữ số thập phân.");
    }

    // TƯ DUY: Nhận một số và trả về kết quả làm tròn hai chữ số thập phân.
    public static decimal Round(decimal value)
    {
        // Bước 1: Khi đúng giữa hai mức, làm tròn theo hướng ra xa số 0.
        return decimal.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
