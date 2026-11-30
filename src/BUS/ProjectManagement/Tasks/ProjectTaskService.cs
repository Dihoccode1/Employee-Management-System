using System.Collections;
using DAO.ProjectManagement.Tasks;
using DTO.ProjectManagement.Tasks;

namespace BUS.ProjectManagement.Tasks;

// Kiểm tra dữ liệu công việc rồi chuyển thao tác cho DAO.
public sealed class ProjectTaskService
{
    private readonly IProjectTaskDao _dao;

    public ProjectTaskService(IProjectTaskDao dao)
    {
        _dao = dao;
    }

    public Task<List<ProjectTaskDto>> GetAllAsync()
    {
        return _dao.GetAllAsync();
    }

    // Kiểm tra dữ liệu; Id = 0 thì thêm mới, còn lại thì cập nhật.
    public async Task<int> SaveAsync(ProjectTaskDto item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        ProjectValidation.PositiveId(item.ProjectDetailId, "chi tiết dự án");
        item.Name = ProjectValidation.RequiredText(item.Name, "tên công việc", 200);
        item.Description = ProjectValidation.OptionalText(item.Description, "mô tả", 2000);
        item.Type = ProjectValidation.OptionalText(item.Type, "loại công việc", 100);
        item.Priority = ProjectValidation.OptionalText(item.Priority, "mức độ ưu tiên", 50);
        item.Notes = ProjectValidation.OptionalText(item.Notes, "ghi chú", 2000);
        ProjectValidation.Number(item.EstimatedHours, "Số giờ dự kiến", 99999999.99m);
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Dates(item.StartDate, item.Deadline, item.CompletedDate);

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

    // Lọc theo mã, trạng thái, tên, loại hoặc mức ưu tiên.
    // xét string.conains với StringComparison.OrdinalIgnoreCase
    public List<ProjectTaskDto> Search(ArrayList source, string keyword)
    {
        keyword = keyword.Trim();
        var result = new List<ProjectTaskDto>();
        foreach (ProjectTaskDto item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Type.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Priority.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }
}