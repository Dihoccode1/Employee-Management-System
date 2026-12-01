namespace DAO;

public sealed class ProjectLookupDao
{
    private readonly MyConnection _connectionFactory;

    public ProjectLookupDao(MyConnection connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public Task<List<Lookup>> GetDepartmentsAsync()
    {
        return ReadAsync("SELECT Department_ID, Department_ID + N' - ' + Name AS Name FROM dbo.Departments ORDER BY Name;");
    }

    public Task<List<Lookup>> GetEmployeesAsync()
    {
        // Giữ cả nhân viên đã nghỉ để vẫn xem/sửa được dữ liệu lịch sử.
        return ReadAsync("SELECT Employee_ID, Employee_ID + N' - ' + FullName AS Name FROM dbo.Employees ORDER BY FullName;");
    }

    private async Task<List<Lookup>> ReadAsync(string query)
    {
        var items = new List<Lookup>();
        using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        // query chỉ nhận các câu SQL cố định ở hai hàm phía trên.
        command.CommandText = query;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(new Lookup { Id = reader.GetString(0), Name = reader.GetString(1) });
        return items;
    }
}
