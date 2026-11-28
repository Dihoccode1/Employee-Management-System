using DTO.ProjectManagement.Tasks;

namespace DAO.ProjectManagement.Tasks;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
// Hợp đồng truy cập công việc dùng bởi ProjectTaskService.cs và DAO giả lập trong kiểm thử.
public interface IProjectTaskDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<ProjectTaskDto>> GetAllAsync();
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task<int> InsertAsync(ProjectTaskDto item);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(ProjectTaskDto item);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(int id);
}
