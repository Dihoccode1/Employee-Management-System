using System.Collections;
using DAO;

namespace BUS;

public sealed class ProjectTaskBUS
{
    private readonly IProjectTaskDAO _dao;

    public ProjectTaskBUS(IProjectTaskDAO dao)
    {
        _dao = dao;
    }

    public Task<List<ProjectTask>> GetAllAsync()
    {
        return _dao.GetAllAsync();
    }

    public Task<string> GetNextIdPreviewAsync() => _dao.GetNextIdPreviewAsync();

    public async Task<string> SaveAsync(ProjectTask item)
    {
        Validate(item);
        if (string.IsNullOrEmpty(item.Id)) return await _dao.AddAsync(item);
        await _dao.UpdateAsync(item);
        return item.Id;
    }

    public Task<string> AddWithNewDetailAsync(string project_id,ProjectTask item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.PositiveId(project_id,"dự án");
        if(!string.IsNullOrEmpty(item.Id))throw new ArgumentException("Công việc mới phải để trống mã.");
        Validate(item,true);
        return _dao.AddWithNewDetailAsync(project_id,item);
    }

    private static void Validate(ProjectTask item,bool create_detail=false)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        if(string.IsNullOrEmpty(item.Id))
        {
            if(item.CompletedDate is DateTime completed) CreationPeriodValidation.Day(completed,"Ngày hoàn thành công việc");
        }
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        if(!create_detail) ProjectValidation.PositiveId(item.ProjectDetailId, "chi tiết dự án");
        item.Name = ProjectValidation.RequiredText(item.Name, "tên công việc", 200);
        item.Description = ProjectValidation.OptionalText(item.Description, "mô tả", 2000);
        item.Type = ProjectValidation.OptionalText(item.Type, "loại công việc", 100);
        item.Priority = ProjectValidation.OptionalText(item.Priority, "mức độ ưu tiên", 50);
        item.Notes = ProjectValidation.OptionalText(item.Notes, "ghi chú", 2000);
        ProjectValidation.Number(item.EstimatedHours, "Số giờ dự kiến", 99999999.99m);
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Dates(item.StartDate, item.Deadline, item.CompletedDate);

    }

    public Task DeleteAsync(string id)
    {
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // Mỗi khoảng số/ngày là một tiêu chí, giữ đúng hai cận khi ghép OR.
    public List<ProjectTask> SearchFiltered(ArrayList source, ProjectTaskSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.ProgressFrom.HasValue) ProjectValidation.Number(filter.ProgressFrom.Value, "Tiến độ từ", 100);
        if (filter.ProgressTo.HasValue) ProjectValidation.Number(filter.ProgressTo.Value, "Tiến độ đến", 100);
        if (filter.ProgressFrom > filter.ProgressTo) throw new ArgumentException("Tiến độ từ không được lớn hơn Tiến độ đến.");
        if (filter.StartFrom?.Date > filter.StartTo?.Date) throw new ArgumentException("Ngày bắt đầu từ không được sau ngày đến.");
        var criteria = new List<Func<ProjectTask, bool>>();
        string id = filter.Id.Trim(), name = filter.Name.Trim(), detail_id = filter.ProjectDetailId.Trim();
        string project_id = filter.ProjectId.Trim();
        string type = filter.Type.Trim(), priority = filter.Priority.Trim(), status = filter.Status.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (name.Length > 0) criteria.Add(item => item.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (project_id.Length > 0) criteria.Add(item => string.Equals(item.ProjectId, project_id, StringComparison.OrdinalIgnoreCase));
        if (detail_id.Length > 0) criteria.Add(item => string.Equals(item.ProjectDetailId, detail_id, StringComparison.OrdinalIgnoreCase));
        if (type.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.Type,type,StringComparison.OrdinalIgnoreCase):item.Type.Contains(type, StringComparison.OrdinalIgnoreCase));
        if (priority.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.Priority,priority,StringComparison.OrdinalIgnoreCase):item.Priority.Contains(priority, StringComparison.OrdinalIgnoreCase));
        if (status.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.Status,status,StringComparison.OrdinalIgnoreCase):item.Status.Contains(status, StringComparison.OrdinalIgnoreCase));
        if (filter.ProgressFrom.HasValue || filter.ProgressTo.HasValue)
            criteria.Add(item => (!filter.ProgressFrom.HasValue || item.CompletionPercentage >= filter.ProgressFrom.Value)
                && (!filter.ProgressTo.HasValue || item.CompletionPercentage <= filter.ProgressTo.Value));
        if (filter.StartFrom.HasValue || filter.StartTo.HasValue)
            criteria.Add(item => (!filter.StartFrom.HasValue || item.StartDate.Date >= filter.StartFrom.Value.Date)
                && (!filter.StartTo.HasValue || item.StartDate.Date <= filter.StartTo.Value.Date));
        if (filter.ExcludeMatches && criteria.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return source.OfType<ProjectTask>().Where(item =>
        {
            bool matches = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(item)) : criteria.All(test => test(item)));
            return filter.ExcludeMatches ? !matches : matches;
        }).ToList();
    }

    public List<ProjectTask> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        keyword = keyword.Trim();
        var result = new List<ProjectTask>();
        foreach (ProjectTask item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectId.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Type.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Priority.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }
}
