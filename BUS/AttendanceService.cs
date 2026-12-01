using System.Collections;
using DAO;

namespace BUS;

public sealed class AttendanceService(AttendanceDao attendance_dao)
{
    public Task<List<Attendance>> GetAllAsync() => attendance_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => attendance_dao.GetNextIdPreviewAsync();

    public Task<string> SaveAsync(Attendance record)
    {
        if (record.Id is null || string.IsNullOrWhiteSpace(record.EmployeeId) || string.IsNullOrWhiteSpace(record.AttendanceStatusId))
            throw new ArgumentException("Hãy chọn nhân viên và trạng thái chấm công.");
        if (record.WorkDate == default)
            throw new ArgumentException("Ngày chấm công không hợp lệ.");

        // Kiểu TIME của SQL Server chỉ lưu thời điểm trong một ngày.
        if (record.CheckIn < TimeSpan.Zero || record.CheckIn >= TimeSpan.FromDays(1) ||
            record.CheckOut < TimeSpan.Zero || record.CheckOut >= TimeSpan.FromDays(1))
            throw new ArgumentException("Giờ vào và giờ ra phải nằm trong ngày.");

        return attendance_dao.SaveAsync(record);
    }

    public Task DeleteAsync(string record_id)
    {
        if (string.IsNullOrWhiteSpace(record_id))
            throw new ArgumentException("Hãy chọn bản ghi chấm công cần xóa.");

        return attendance_dao.DeleteAsync(record_id);
    }

    // Lọc danh sách đã tải theo yêu cầu tìm kiếm trên ArrayList của môn học.
    public List<Attendance> SearchFiltered(ArrayList source, string status_id, AttendanceSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.WorkFrom?.Date > filter.WorkTo?.Date)
            throw new ArgumentException("Từ ngày không được sau Đến ngày.");
        var criteria = new List<Func<Attendance, bool>>();
        string code = filter.Code.Trim(), employee = filter.Employee.Trim();
        if (code.Length > 0) criteria.Add(item => item.Id.Contains(code, StringComparison.OrdinalIgnoreCase));
        if (employee.Length > 0) criteria.Add(item => item.EmployeeId.Contains(employee, StringComparison.OrdinalIgnoreCase)
            || item.EmployeeName.Contains(employee, StringComparison.OrdinalIgnoreCase));
        if (filter.WorkFrom.HasValue || filter.WorkTo.HasValue)
            criteria.Add(item => (!filter.WorkFrom.HasValue || item.WorkDate.Date >= filter.WorkFrom.Value.Date)
                && (!filter.WorkTo.HasValue || item.WorkDate.Date <= filter.WorkTo.Value.Date));
        if (filter.ExcludeMatches && criteria.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        // Trạng thái của bảng chính luôn giới hạn kết quả, kể cả OR/NOT.
        return source.OfType<Attendance>().Where(item => item.AttendanceStatusId == status_id).Where(item =>
        {
            bool matches = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(item)) : criteria.All(test => test(item)));
            return filter.ExcludeMatches ? !matches : matches;
        }).ToList();
    }

    public List<Attendance> Search(ArrayList source, string status_id, string keyword)
    {
        string term = keyword.Trim();
        return source.Cast<Attendance>()
            .Where(record => record.AttendanceStatusId == status_id)
            .Where(record => record.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                             record.EmployeeId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                             record.EmployeeName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                             record.WorkDate.ToString("dd/MM/yyyy").Contains(term, StringComparison.Ordinal))
            .ToList();
    }
}
