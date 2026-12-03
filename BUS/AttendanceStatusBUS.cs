using System.Collections;
using DAO;

namespace BUS;

// BUS kiểm tra dữ liệu trạng thái trước khi gọi DAO.
public sealed class AttendanceStatusBUS(AttendanceStatusDAO status_dao)
{
    public Task<List<AttendanceStatusInfo>> GetAllAsync() => status_dao.GetAllAsync();

    public Task<string> GetNextIdPreviewAsync() => status_dao.GetNextIdPreviewAsync();

    public Task<string> SaveAsync(AttendanceStatusInfo status)
    {
        if (status.Id is null)
            throw new ArgumentException("Mã trạng thái không hợp lệ.");

        string status_name = status.AttendanceStatus.Trim();
        string description = status.Description.Trim();
        if (status_name.Length is 0 or > 50)
            throw new ArgumentException("Tên trạng thái phải có từ 1 đến 50 ký tự.");
        if (description.Length > 500)
            throw new ArgumentException("Mô tả tối đa 500 ký tự.");

        return status_dao.SaveAsync(status.Id, status_name, description);
    }

    public Task DeleteAsync(string status_id)
    {
        if (string.IsNullOrWhiteSpace(status_id))
            throw new ArgumentException("Hãy chọn trạng thái cần xóa.");

        return status_dao.DeleteAsync(status_id);
    }

    public List<AttendanceStatusInfo> SearchFiltered(ArrayList source, AttendanceStatusSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        var criteria = new List<Func<AttendanceStatusInfo, bool>>();
        string id = filter.Id.Trim(), name = filter.Name.Trim(), description = filter.Description.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (name.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.AttendanceStatus,name,StringComparison.OrdinalIgnoreCase):item.AttendanceStatus.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (description.Length > 0) criteria.Add(item => item.Description.Contains(description, StringComparison.OrdinalIgnoreCase));
        if (filter.ExcludeMatches && criteria.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return source.OfType<AttendanceStatusInfo>().Where(item =>
        {
            bool matches = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(item)) : criteria.All(test => test(item)));
            return filter.ExcludeMatches ? !matches : matches;
        }).ToList();
    }

    public List<AttendanceStatusInfo> Search(ArrayList source, string term)
    {
        string keyword = term.Trim();
        return source.Cast<AttendanceStatusInfo>()
            .Where(status => status.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                             status.AttendanceStatus.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                             status.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
