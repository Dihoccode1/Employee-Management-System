using System.Collections;
using DAO;

namespace BUS;

public sealed class AttendanceBUS(AttendanceDAO attendance_dao)
{
    public Task<List<Attendance>> GetAllAsync() => attendance_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => attendance_dao.GetNextIdPreviewAsync();

    public Task<string> SaveAsync(Attendance record)
    {
        if (record.Id is null || string.IsNullOrWhiteSpace(record.EmployeeId) || string.IsNullOrWhiteSpace(record.AttendanceStatusId))
            throw new ArgumentException("Hãy chọn nhân viên và trạng thái chấm công.");
        if (record.WorkDate == default)
            throw new ArgumentException("Ngày chấm công không hợp lệ.");
        if(string.IsNullOrEmpty(record.Id)) CreationPeriodValidation.Day(record.WorkDate,"Ngày chấm công");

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
        string id = filter.Id.Trim(), emp = filter.Employee.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (emp.Length > 0) criteria.Add(item => item.EmployeeId.Contains(emp, StringComparison.OrdinalIgnoreCase)
            || item.EmployeeName.Contains(emp, StringComparison.OrdinalIgnoreCase));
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

    public List<Attendance> Search(ArrayList source, string status_id, string term)
    {
        string keyword = term.Trim();
        return source.Cast<Attendance>()
            .Where(record => record.AttendanceStatusId == status_id)
            .Where(record => record.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                             record.EmployeeId.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                             record.EmployeeName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                             record.WorkDate.ToString("dd/MM/yyyy").Contains(keyword, StringComparison.Ordinal))
            .ToList();
    }
}
