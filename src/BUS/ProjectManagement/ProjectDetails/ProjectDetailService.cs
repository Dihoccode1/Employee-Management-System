using System.Collections;
using DAO.ProjectManagement.ProjectDetails;
using DTO.ProjectManagement.ProjectDetails;

namespace BUS.ProjectManagement.ProjectDetails;

// Kiểm tra chi tiết dự án cho ProjectDetailForm.cs và gọi DAO để đọc, ghi.
public sealed class ProjectDetailService
{
    private readonly IProjectDetailDao _dao;

    // TƯ DUY: Nhận DAO để khởi tạo xử lý chi tiết dự án.
    public ProjectDetailService(IProjectDetailDao dao)
    {
        // Bước 1: Giữ DAO để dùng chung cho các thao tác đọc và ghi chi tiết dự án.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách chi tiết dự án đã lưu.
    public Task<List<ProjectDetailDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _dao.GetAllAsync();
    }

    // TƯ DUY: Nhận dữ liệu chi tiết dự án, trả về kết quả lưu hoặc báo lỗi.
    public async Task<int> SaveAsync(ProjectDetailDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        ProjectValidation.PositiveId(item.ProjectId, "dự án");
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Number(item.Allowance, "Phụ cấp", ProjectValidation.MaximumMoney);
        ProjectValidation.Number(item.Bonus, "Tiền thưởng", ProjectValidation.MaximumMoney);

        // Mã bằng 0 nghĩa là thêm mới; mã lớn hơn 0 nghĩa là cập nhật.
        if (item.Id == 0)
            return await _dao.InsertAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chi tiết dự án.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các chi tiết dự án phù hợp.
    public List<ProjectDetailDto> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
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
    // TƯ DUY: Nhận danh sách và điều kiện, trả về các chi tiết dự án phù hợp.
    public List<ProjectDetailDto> SearchByProject(ArrayList source, int project_id, string? keyword = null)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var result = new List<ProjectDetailDto>();
        if (project_id <= 0)
            return result;

        string trimmed_keyword = keyword?.Trim() ?? string.Empty;
        foreach (object? obj in source)
        {
            if (obj is not ProjectDetailDto item || item.ProjectId != project_id)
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
