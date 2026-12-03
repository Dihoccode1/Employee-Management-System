namespace DAO;

public sealed class ProjectLookupDAO
{
    private readonly MyConnection _connection_factory;

    public ProjectLookupDAO(MyConnection connection_factory)
    {
        _connection_factory = connection_factory;
    }

    public Task<List<LookupItem>> GetDepartmentsAsync()
    {
        return ReadAsync("SELECT Department_ID, Department_ID + N' - ' + Name AS Name FROM dbo.Departments ORDER BY Name;");
    }

    public Task<List<LookupItem>> GetEmployeesAsync()
    {
        // Giữ cả nhân viên đã nghỉ để vẫn xem/sửa được dữ liệu lịch sử.
        return ReadAsync("SELECT Employee_ID, Employee_ID + N' - ' + FullName AS Name FROM dbo.Employees ORDER BY FullName;");
    }

    private async Task<List<LookupItem>> ReadAsync(string query)
    {
        var items = new List<LookupItem>();
        using var connection = _connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        // query chỉ nhận các câu SQL cố định ở hai hàm phía trên.
        command.CommandText = query;
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(new LookupItem { Id = reader.GetString(0), Name = reader.GetString(1) });
        return items;
    }
}
