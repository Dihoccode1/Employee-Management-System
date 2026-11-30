using DAO.Infrastructure;
using DTO.ProjectManagement;

namespace DAO.ProjectManagement;

// Đọc phòng ban và nhân viên để các màn hình dự án hiển thị danh sách chọn.
public sealed class ProjectLookupDao
{
    private readonly MyConnection _connectionFactory;

    public ProjectLookupDao(MyConnection connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // Lấy danh sách phòng ban để người dùng chọn trong form dự án.
    public Task<List<LookupDto>> GetDepartmentsAsync()
    {
        return ReadAsync("SELECT Id, Code + N' - ' + Name AS Name FROM dbo.Departments ORDER BY Name;");
    }

    // Giữ cả nhân viên đã nghỉ để vẫn xem hoặc sửa được dữ liệu lịch sử.
    public Task<List<LookupDto>> GetEmployeesAsync()
    {
        return ReadAsync("SELECT Id, EmployeeCode + N' - ' + FullName AS Name FROM dbo.Employees ORDER BY FullName;");
    }

    // Chạy câu SQL rồi đổi từng dòng thành LookupDto.
    private async Task<List<LookupDto>> ReadAsync(string sql)
    {
        var items = new List<LookupDto>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
            items.Add(new LookupDto { Id = reader.GetInt32(0), Name = reader.GetString(1) });

        return items;
    }
}
