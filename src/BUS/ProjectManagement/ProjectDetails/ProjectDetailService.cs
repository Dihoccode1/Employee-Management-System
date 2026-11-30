using System.Collections;
using DAO.ProjectManagement.ProjectDetails;
using DTO.ProjectManagement.ProjectDetails;

namespace BUS.ProjectManagement.ProjectDetails;

// Kiểm tra dữ liệu chi tiết dự án rồi chuyển thao tác cho DAO.
public sealed class ProjectDetailService
{
    private readonly IProjectDetailDao _dao;

    public ProjectDetailService(IProjectDetailDao dao)
    {
        _dao = dao;
    }

    public Task<List<ProjectDetailDto>> GetAllAsync()
    {
        return _dao.GetAllAsync();
    }

    // Kiểm tra dữ liệu; Id = 0 thì thêm mới, còn lại thì cập nhật.
    public async Task<int> SaveAsync(ProjectDetailDto item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        ProjectValidation.PositiveId(item.ProjectId, "dự án");
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Number(item.Allowance, "Phụ cấp", ProjectValidation.MaximumMoney);
        ProjectValidation.Number(item.Bonus, "Tiền thưởng", ProjectValidation.MaximumMoney);

        if (item.Id == 0)
            return await _dao.InsertAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    public Task DeleteAsync(int id)
    {
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // Lọc theo mã, trạng thái hoặc tên dự án.
    public List<ProjectDetailDto> Search(ArrayList source, string keyword)
    {
        keyword = keyword.Trim();
        var result = new List<ProjectDetailDto>();
        foreach (ProjectDetailDto item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }

    /// <summary>Lọc các chi tiết thuộc một dự án trên ArrayList (phục vụ màn hình Main–Sub).</summary>
    // Lọc theo dự án trước, rồi lọc tiếp theo từ khóa nếu có.
    // xét string.conains với StringComparison.OrdinalIgnoreCase
    public List<ProjectDetailDto> SearchByProject(ArrayList source, int project_id, string? keyword = null)
    {
      var result = new List<ProjectDetailDto>();
      if(project_id <= 0)
        {
            return result;
        }
        string keywordTrimmed = keyword?.Trim() ?? string.Empty;
        foreach (ProjectDetailDto item in source)
        {
            if(item == null || item.ProjectId != project_id) continue;
             if (string.IsNullOrEmpty(keywordTrimmed) ||
                item.Id.ToString().Contains(keywordTrimmed, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keywordTrimmed, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keywordTrimmed, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
      return result;
    }
}
