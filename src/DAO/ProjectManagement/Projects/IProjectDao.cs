using DTO.ProjectManagement.Projects;

namespace DAO.ProjectManagement.Projects;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
// Hợp đồng truy cập dự án dùng bởi ProjectService.cs và DAO giả lập trong kiểm thử.
public interface IProjectDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<ProjectDto>> GetAllAsync();
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task<int> InsertAsync(ProjectDto item);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(ProjectDto item);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(int id);
}
