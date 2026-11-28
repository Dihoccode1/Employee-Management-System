using System.Collections;
using DAO.ProjectManagement.Tasks;
using DTO.ProjectManagement.Tasks;

namespace BUS.ProjectManagement.Tasks;

// Kiểm tra công việc cho ProjectTaskForm.cs và gọi DAO để đọc, ghi.
public sealed class ProjectTaskService
{
    private readonly IProjectTaskDao _dao;

    // TƯ DUY: Nhận DAO để khởi tạo xử lý công việc dự án.
    public ProjectTaskService(IProjectTaskDao dao)
    {
        // Bước 1: Giữ DAO để dùng chung cho các thao tác đọc và ghi công việc dự án.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách công việc dự án đã lưu.
    public Task<List<ProjectTaskDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _dao.GetAllAsync();
    }

    // TƯ DUY: Nhận dữ liệu công việc dự án, trả về kết quả lưu hoặc báo lỗi.
    public async Task<int> SaveAsync(ProjectTaskDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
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

        // Mã bằng 0 nghĩa là thêm mới; mã lớn hơn 0 nghĩa là cập nhật.
        if (item.Id == 0)
            return await _dao.InsertAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa công việc dự án.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các công việc dự án phù hợp.
    public List<ProjectTaskDto> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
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
