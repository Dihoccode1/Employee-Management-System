using System.Collections;
using DAO;

namespace BUS;

public sealed class ProjectDetailBUS
{
    private readonly IProjectDetailDAO _dao;

    public ProjectDetailBUS(IProjectDetailDAO dao)
    {
        _dao = dao;
    }

    public Task<List<ProjectDetail>> GetAllAsync()
    {
        return _dao.GetAllAsync();
    }

    public Task<string> GetNextIdPreviewAsync() => _dao.GetNextIdPreviewAsync();

    public async Task<string> SaveAsync(ProjectDetail item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        ProjectValidation.PositiveId(item.ProjectId, "dự án");
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Number(item.Allowance, "Phụ cấp", ProjectValidation.MaximumMoney);
        ProjectValidation.Number(item.Bonus, "Tiền thưởng", ProjectValidation.MaximumMoney);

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

    // Phạm vi dự án luôn bắt buộc, kể cả khi người dùng chọn OR hoặc NOT.
    public List<ProjectDetail> SearchFiltered(ArrayList source, string project_id, ProjectDetailSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.ProgressFrom.HasValue) ProjectValidation.Number(filter.ProgressFrom.Value, "Tiến độ từ", 100);
        if (filter.ProgressTo.HasValue) ProjectValidation.Number(filter.ProgressTo.Value, "Tiến độ đến", 100);
        if (filter.AllowanceFrom.HasValue) ProjectValidation.Number(filter.AllowanceFrom.Value, "Phụ cấp từ", ProjectValidation.MaximumMoney);
        if (filter.AllowanceTo.HasValue) ProjectValidation.Number(filter.AllowanceTo.Value, "Phụ cấp đến", ProjectValidation.MaximumMoney);
        if (filter.BonusFrom.HasValue) ProjectValidation.Number(filter.BonusFrom.Value, "Thưởng từ", ProjectValidation.MaximumMoney);
        if (filter.BonusTo.HasValue) ProjectValidation.Number(filter.BonusTo.Value, "Thưởng đến", ProjectValidation.MaximumMoney);
        if (filter.ProgressFrom > filter.ProgressTo) throw new ArgumentException("Tiến độ từ không được lớn hơn Tiến độ đến.");
        if (filter.AllowanceFrom > filter.AllowanceTo) throw new ArgumentException("Phụ cấp từ không được lớn hơn Phụ cấp đến.");
        if (filter.BonusFrom > filter.BonusTo) throw new ArgumentException("Thưởng từ không được lớn hơn Thưởng đến.");
        var criteria = new List<Func<ProjectDetail, bool>>();
        string id = filter.Id.Trim(), status = filter.Status.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (status.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.Status,status,StringComparison.OrdinalIgnoreCase):item.Status.Contains(status, StringComparison.OrdinalIgnoreCase));
        if (filter.ProgressFrom.HasValue || filter.ProgressTo.HasValue)
            criteria.Add(item => (!filter.ProgressFrom.HasValue || item.CompletionPercentage >= filter.ProgressFrom.Value)
                && (!filter.ProgressTo.HasValue || item.CompletionPercentage <= filter.ProgressTo.Value));
        if (filter.AllowanceFrom.HasValue || filter.AllowanceTo.HasValue)
            criteria.Add(item => (!filter.AllowanceFrom.HasValue || item.Allowance >= filter.AllowanceFrom.Value)
                && (!filter.AllowanceTo.HasValue || item.Allowance <= filter.AllowanceTo.Value));
        if (filter.BonusFrom.HasValue || filter.BonusTo.HasValue)
            criteria.Add(item => (!filter.BonusFrom.HasValue || item.Bonus >= filter.BonusFrom.Value)
                && (!filter.BonusTo.HasValue || item.Bonus <= filter.BonusTo.Value));
        if (filter.ExcludeMatches && criteria.Count == 0) throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        if (string.IsNullOrWhiteSpace(project_id)) return new List<ProjectDetail>();
        return source.OfType<ProjectDetail>().Where(item => item.ProjectId == project_id).Where(item =>
        {
            bool matches = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(item)) : criteria.All(test => test(item)));
            return filter.ExcludeMatches ? !matches : matches;
        }).ToList();
    }

    public List<ProjectDetail> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        keyword = keyword.Trim();
        var result = new List<ProjectDetail>();
        foreach (ProjectDetail item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }

    /// <summary>Lọc các chi tiết thuộc một dự án trên ArrayList (phục vụ màn hình Main–Sub).</summary>
    public List<ProjectDetail> SearchByProject(ArrayList source, string project_id, string? keyword = null)
    {
        var result = new List<ProjectDetail>();
        if (string.IsNullOrWhiteSpace(project_id))
            return result;

        string trimmed_keyword = keyword?.Trim() ?? string.Empty;
        foreach (object? instance in source)
        {
            if (instance is not ProjectDetail item || item.ProjectId != project_id)
                continue;

            if (string.IsNullOrEmpty(trimmed_keyword) ||
                item.Id.ToString().Contains(trimmed_keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(trimmed_keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(trimmed_keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }
}
