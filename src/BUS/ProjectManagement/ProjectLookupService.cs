using DAO.ProjectManagement;
using DTO.ProjectManagement;

namespace BUS.ProjectManagement;

// Cung cấp danh sách lựa chọn từ ProjectLookupDao.cs cho các form dự án.
public sealed class ProjectLookupService
{
    private readonly ProjectLookupDao _dao;

    // TƯ DUY: Nhận DAO tra cứu để khởi tạo danh sách lựa chọn dự án.
    public ProjectLookupService(ProjectLookupDao dao)
    {
        // Bước 1: Giữ DAO để lấy phòng ban và nhân viên theo yêu cầu.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<LookupDto>> GetDepartmentsAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _dao.GetDepartmentsAsync();
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<LookupDto>> GetEmployeesAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _dao.GetEmployeesAsync();
    }
}
