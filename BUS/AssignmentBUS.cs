using System.Collections;
using DAO;

namespace BUS;

public sealed class AssignmentBUS
{
    private readonly IAssignmentDAO _dao;

    public AssignmentBUS(IAssignmentDAO dao)
    {
        _dao = dao;
    }

    public Task<List<Assignment>> GetAllAsync()
    {
        return _dao.GetAllAsync();
    }

    public Task<string> GetNextIdPreviewAsync() => _dao.GetNextIdPreviewAsync();

    public async Task<string> SaveAsync(Assignment item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        if(string.IsNullOrEmpty(item.Id))
        {
            CreationPeriodValidation.Day(item.AssignedDate,"Ngày phân công");
            if(item.CompletedDate is DateTime completed) CreationPeriodValidation.Day(completed,"Ngày hoàn thành phân công");
        }
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        ProjectValidation.PositiveId(item.TaskId, "công việc");
        ProjectValidation.PositiveId(item.EmployeeId, "nhân viên");
        item.Notes = ProjectValidation.OptionalText(item.Notes, "ghi chú", 2000);
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Number(item.ContributionScore, "Điểm đóng góp", 100);
        ProjectValidation.Dates(item.StartDate, item.Deadline, item.CompletedDate);

        // Mã rỗng là thêm mới; mã đã có xác định bản ghi cần cập nhật.
        if (string.IsNullOrEmpty(item.Id))
            return await _dao.AddAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    public Task DeleteAsync(string id)
    {
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // Lọc ArrayList tại BUS; không dựng câu SQL từ giá trị trên giao diện.
    public List<Assignment> SearchFiltered(ArrayList source, AssignmentSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.ProgressFrom.HasValue) ProjectValidation.Number(filter.ProgressFrom.Value, "Tiến độ từ", 100);
        if (filter.ProgressTo.HasValue) ProjectValidation.Number(filter.ProgressTo.Value, "Tiến độ đến", 100);
        if (filter.ScoreFrom.HasValue) ProjectValidation.Number(filter.ScoreFrom.Value, "Điểm từ", 100);
        if (filter.ScoreTo.HasValue) ProjectValidation.Number(filter.ScoreTo.Value, "Điểm đến", 100);
        if (filter.ProgressFrom > filter.ProgressTo) throw new ArgumentException("Tiến độ từ không được lớn hơn Tiến độ đến.");
        if (filter.ScoreFrom > filter.ScoreTo) throw new ArgumentException("Điểm từ không được lớn hơn Điểm đến.");
        if (filter.AssignedFrom?.Date > filter.AssignedTo?.Date) throw new ArgumentException("Ngày phân công từ không được sau ngày đến.");
        var criteria = new List<Func<Assignment, bool>>();
        string id = filter.Id.Trim(), task_id = filter.TaskId.Trim(), employee_id = filter.EmployeeId.Trim(), status = filter.Status.Trim();
        string project_id = filter.ProjectId.Trim(), detail_id = filter.ProjectDetailId.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (project_id.Length > 0) criteria.Add(item => string.Equals(item.ProjectId, project_id, StringComparison.OrdinalIgnoreCase));
        if (detail_id.Length > 0) criteria.Add(item => string.Equals(item.ProjectDetailId, detail_id, StringComparison.OrdinalIgnoreCase));
        if (task_id.Length > 0) criteria.Add(item => string.Equals(item.TaskId, task_id, StringComparison.OrdinalIgnoreCase));
        if (employee_id.Length > 0) criteria.Add(item => item.EmployeeId == employee_id);
        if (status.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.Status,status,StringComparison.OrdinalIgnoreCase):item.Status.Contains(status, StringComparison.OrdinalIgnoreCase));
        if (filter.ProgressFrom.HasValue || filter.ProgressTo.HasValue)
            criteria.Add(item => (!filter.ProgressFrom.HasValue || item.CompletionPercentage >= filter.ProgressFrom.Value)
                && (!filter.ProgressTo.HasValue || item.CompletionPercentage <= filter.ProgressTo.Value));
        if (filter.ScoreFrom.HasValue || filter.ScoreTo.HasValue)
            criteria.Add(item => (!filter.ScoreFrom.HasValue || item.ContributionScore >= filter.ScoreFrom.Value)
                && (!filter.ScoreTo.HasValue || item.ContributionScore <= filter.ScoreTo.Value));
        if (filter.AssignedFrom.HasValue || filter.AssignedTo.HasValue)
            criteria.Add(item => (!filter.AssignedFrom.HasValue || item.AssignedDate.Date >= filter.AssignedFrom.Value.Date)
                && (!filter.AssignedTo.HasValue || item.AssignedDate.Date <= filter.AssignedTo.Value.Date));
        if (filter.ExcludeMatches && criteria.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return source.OfType<Assignment>().Where(item =>
        {
            bool matches = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(item)) : criteria.All(test => test(item)));
            return filter.ExcludeMatches ? !matches : matches;
        }).ToList();
    }

    public List<Assignment> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        keyword = keyword.Trim();
        var result = new List<Assignment>();
        foreach (Assignment item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.TaskName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.EmployeeName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectId.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }
}
