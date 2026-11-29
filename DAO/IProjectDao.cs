namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
// Hợp đồng truy cập dự án dùng bởi ProjectService.cs và DAO giả lập trong kiểm thử.
public interface IProjectDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<Project>> GetAllAsync();
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task<int> InsertAsync(Project item);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(Project item);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(int id);
}
