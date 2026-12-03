using System.Globalization;
using System.Text;
using DAO;

namespace BUS;

// Tìm nhanh chỉ xét nhân viên; bộ lọc nâng cao vẫn xử lý kỳ lương, trạng thái và số tiền.
public static class EmployeeQuickSearchBUS
{
    public static bool Supports<T>() => typeof(T) == typeof(Payroll) || typeof(T) == typeof(PenaltyInfo)
        || typeof(T) == typeof(MonthlyAttendance) || typeof(T) == typeof(EmployeeAllowance)
        || typeof(T) == typeof(EmployeeReward) || typeof(T) == typeof(Attendance);

    public static List<LookupItem> GetEmployees<T>(IEnumerable<T> records) => records
        .Select(item => Employee(item!)).Where(item => item.Id.Length > 0)
        .DistinctBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
        .OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase).ToList();

    public static List<LookupItem> Suggest(IEnumerable<LookupItem> employees, string keyword)
    {
        string query = Normalize(keyword.Trim());
        return employees.Where(item => Contains(item.Name, query)).Take(30).ToList();
    }

    public static List<T> Search<T>(IEnumerable<T> records, string keyword, string selected_employee_id = "")
    {
        string query = Normalize(keyword.Trim());
        return records.Where(item =>
        {
            var employee = Employee(item!);
            // Chọn gợi ý phải khớp đúng mã, tránh lấy thêm người trùng tên hoặc mã gần giống.
            return selected_employee_id.Length > 0
                ? string.Equals(employee.Id, selected_employee_id, StringComparison.OrdinalIgnoreCase)
                : query.Length == 0 || Contains(employee.Name, query);
        }).ToList();
    }

    private static LookupItem Employee(object item)
    {
        var (id, name) = item switch
        {
            Payroll value => (value.EmployeeId, value.EmployeeName),
            PenaltyInfo value => (value.EmployeeId, value.EmployeeName),
            MonthlyAttendance value => (value.EmployeeId, value.EmployeeName),
            EmployeeAllowance value => (value.EmployeeId, value.EmployeeName),
            EmployeeReward value => (value.EmployeeId, value.EmployeeName),
            Attendance value => (value.EmployeeId, value.EmployeeName),
            _ => throw new ArgumentException("Bảng không có thông tin nhân viên để tìm nhanh.")
        };
        id = id.Trim();
        name = name.Trim();
        // Một số DAO đã trả tên kèm mã; không ghép thành NV001 - NV001 - Họ tên.
        foreach (string separator in new[] { " - ", " — " })
            if (name.StartsWith(id + separator, StringComparison.OrdinalIgnoreCase))
            {
                name = name[(id.Length + separator.Length)..].Trim();
                break;
            }
        return new LookupItem { Id = id, Name = name.Length == 0 ? id : $"{id} - {name}" };
    }

    private static bool Contains(string value, string normalized_query) =>
        Normalize(value).Contains(normalized_query, StringComparison.OrdinalIgnoreCase);

    // Bỏ cả dấu thanh và dấu của ă/â/ê/ô/ơ/ư; đ cần đổi riêng vì không tách bằng FormD.
    private static string Normalize(string value)
    {
        var normalized = new StringBuilder(value.Length);
        foreach (char letter in value.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
                normalized.Append(letter switch { 'đ' => 'd', 'Đ' => 'D', _ => letter });
        return normalized.ToString();
    }
}
