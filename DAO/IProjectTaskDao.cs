namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
// Hợp đồng truy cập công việc dùng bởi ProjectTaskService.cs và DAO giả lập trong kiểm thử.
public interface IProjectTaskDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<ProjectTask>> GetAllAsync();
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task<int> InsertAsync(ProjectTask item);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(ProjectTask item);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(int id);
}
