using DAO.Infrastructure;
using DTO.ProjectManagement;

namespace DAO.ProjectManagement;

// Đọc các mục chọn phòng ban và nhân viên cho ProjectLookupService.cs.
public sealed class ProjectLookupDao
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo DAO tra cứu.
    public ProjectLookupDao(MyConnection connectionFactory)
    {
        // Bước 1: Mở kết nối riêng mỗi khi cần danh sách lựa chọn.
        _connectionFactory = connectionFactory;
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<LookupDto>> GetDepartmentsAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return ReadAsync("SELECT Id, Code + N' - ' + Name AS Name FROM dbo.Departments ORDER BY Name;");
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<LookupDto>> GetEmployeesAsync()
    {
        // Giữ cả nhân viên đã nghỉ để vẫn xem/sửa được dữ liệu lịch sử.
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return ReadAsync("SELECT Id, EmployeeCode + N' - ' + FullName AS Name FROM dbo.Employees ORDER BY FullName;");
    }

    // TƯ DUY: Nhận thông tin câu truy vấn và trả về các dòng kết quả.
    private async Task<List<LookupDto>> ReadAsync(string query)
    {
        // Bước 1: Dùng kết nối riêng và đọc tuần tự các dòng SQL trả về.
        var items = new List<LookupDto>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        // query chỉ nhận các câu SQL cố định ở hai hàm phía trên.
        command.CommandText = query;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(new LookupDto { Id = reader.GetInt32(0), Name = reader.GetString(1) });
        return items;
    }
}
