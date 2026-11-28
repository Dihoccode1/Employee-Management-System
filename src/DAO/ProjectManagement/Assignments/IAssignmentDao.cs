using DTO.ProjectManagement.Assignments;

namespace DAO.ProjectManagement.Assignments;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
// Hợp đồng truy cập phân công dùng bởi AssignmentService.cs và DAO giả lập trong kiểm thử.
public interface IAssignmentDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<AssignmentDto>> GetAllAsync();
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task<int> InsertAsync(AssignmentDto item);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(AssignmentDto item);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(int id);
}
