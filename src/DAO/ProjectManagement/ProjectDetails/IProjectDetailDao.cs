using DTO.ProjectManagement.ProjectDetails;

namespace DAO.ProjectManagement.ProjectDetails;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
// Hợp đồng truy cập chi tiết dự án dùng bởi ProjectDetailService.cs và DAO giả lập trong kiểm thử.
public interface IProjectDetailDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<ProjectDetailDto>> GetAllAsync();
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task<int> InsertAsync(ProjectDetailDto item);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(ProjectDetailDto item);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(int id);
}
