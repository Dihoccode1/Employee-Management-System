using DAO;

namespace BUS;

// Cung cấp danh sách lựa chọn từ TraCuuDuAnDAO.cs cho các màn hình dự án.
public sealed class ProjectLookupBUS
{
    private readonly ProjectLookupDAO _dao;

    // TƯ DUY: Nhận DAO tra cứu để khởi tạo danh sách lựa chọn dự án.
    public ProjectLookupBUS(ProjectLookupDAO dao)
    {
        // Bước 1: Giữ DAO để lấy phòng ban và nhân viên theo yêu cầu.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<LookupItem>> GetDepartmentsAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _dao.GetDepartmentsAsync();
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<LookupItem>> GetEmployeesAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _dao.GetEmployeesAsync();
    }
}
