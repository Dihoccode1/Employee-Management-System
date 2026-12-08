using System.Data;

namespace DAO;

public sealed class ProjectMemberDAO(MyConnection connection_factory)
{
    public async Task JoinAsync(string employee_id, string project_id, DateTime date)
    {
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = """
            IF NOT EXISTS(SELECT 1 FROM dbo.ThanhVienDuAn WITH(UPDLOCK,HOLDLOCK) WHERE Employee_ID=@Employee AND Project_ID=@Project)
                INSERT dbo.ThanhVienDuAn(Employee_ID,Project_ID,JoinedDate) VALUES(@Employee,@Project,@Date);
            """;
        command.Parameters.Add("@Employee",SqlDbType.VarChar,25).Value=employee_id;
        command.Parameters.Add("@Project",SqlDbType.VarChar,25).Value=project_id;
        command.Parameters.Add("@Date",SqlDbType.Date).Value=date;
        await command.ExecuteNonQueryAsync();
    }

    public Task<List<ProjectMember>> GetAsync(string project_id) => new SalarySql(connection_factory).ReadAsync(
        """
        WITH Members AS (
            SELECT Employee_ID,JoinedDate FROM dbo.ThanhVienDuAn WHERE Project_ID=@Project
            UNION ALL
            SELECT a.Employee_ID,a.AssignedDate FROM dbo.PhanCong a
            JOIN dbo.CongViec t ON t.Task_ID=a.Task_ID
            JOIN dbo.ChiTietDuAn d ON d.ProjectDetail_ID=t.ProjectDetail_ID WHERE d.Project_ID=@Project
        )
        SELECT m.Employee_ID,e.FullName,MIN(m.JoinedDate) FROM Members m
        JOIN dbo.NhanVien e ON e.Employee_ID=m.Employee_ID GROUP BY m.Employee_ID,e.FullName ORDER BY m.Employee_ID;
        """, reader=>new ProjectMember(reader.GetString(0),reader.GetString(1),reader.GetDateTime(2)),
        command=>command.Parameters.Add("@Project",SqlDbType.VarChar,25).Value=project_id);
}
