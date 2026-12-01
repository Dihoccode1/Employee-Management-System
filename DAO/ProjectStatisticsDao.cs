using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DAO;

/// <summary>DAO thống kê sử dụng MyConnection; tách truy vấn Projects và ProjectDetails để không nhân bản tiền khi nối bảng con.</summary>
public sealed class ProjectStatisticsDao(MyConnection connection_factory)
{
    public async Task<List<Project>> GetProjectsAsync(CancellationToken cancellation_token = default)
    {
        var items = new List<Project>();
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p.Project_ID,
                   p.Name,
                   p.StartDate,
                   p.EndDate,
                   p.Deadline,
                   p.Description,
                   p.Budget,
                   p.Department_ID,
                   p.Manager_ID,
                   p.Status,
                   d.Name AS DepartmentName,
                   e.FullName AS ManagerName
            FROM dbo.Projects p
            JOIN dbo.Departments d ON d.Department_ID = p.Department_ID
            JOIN dbo.Employees e ON e.Employee_ID = p.Manager_ID
            ORDER BY p.StartDate ASC, p.Project_ID ASC;
            """;

        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
        {
            items.Add(new Project
            {
                Id = reader.GetString(reader.GetOrdinal("Project_ID")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                EndDate = reader.IsDBNull(reader.GetOrdinal("EndDate")) ? null : reader.GetDateTime(reader.GetOrdinal("EndDate")),
                Deadline = reader.GetDateTime(reader.GetOrdinal("Deadline")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                Budget = reader.GetDecimal(reader.GetOrdinal("Budget")),
                DepartmentId = reader.GetString(reader.GetOrdinal("Department_ID")),
                ManagerId = reader.GetString(reader.GetOrdinal("Manager_ID")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                ManagerName = reader.GetString(reader.GetOrdinal("ManagerName"))
            });
        }
        return items;
    }

    public async Task<List<ProjectDetailStatSource>> GetProjectDetailsForStatsAsync(CancellationToken cancellation_token = default)
    {
        // Chỉ nối Projects và ProjectDetails để mỗi dòng phụ cấp/thưởng chỉ được tính đúng 1 lần.
        var items = new List<ProjectDetailStatSource>();
        using var connection = connection_factory.CreateConnection();
        await connection.OpenAsync(cancellation_token);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT pd.ProjectDetail_ID AS ProjectDetail_ID,
                   p.Project_ID AS Project_ID,
                   p.Name AS ProjectName,
                   p.StartDate AS ProjectStartDate,
                   d.Name AS DepartmentName,
                   e.FullName AS ManagerName,
                   pd.Allowance,
                   pd.Bonus
            FROM dbo.ProjectDetails pd
            JOIN dbo.Projects p ON p.Project_ID = pd.Project_ID
            JOIN dbo.Departments d ON d.Department_ID = p.Department_ID
            JOIN dbo.Employees e ON e.Employee_ID = p.Manager_ID
            ORDER BY p.Project_ID ASC, pd.ProjectDetail_ID ASC;
            """;

        using var reader = await command.ExecuteReaderAsync(cancellation_token);
        while (await reader.ReadAsync(cancellation_token))
        {
            items.Add(new ProjectDetailStatSource
            {
                DetailId = reader.GetString(reader.GetOrdinal("ProjectDetail_ID")),
                ProjectId = reader.GetString(reader.GetOrdinal("Project_ID")),
                ProjectName = reader.GetString(reader.GetOrdinal("ProjectName")),
                ProjectStartDate = reader.GetDateTime(reader.GetOrdinal("ProjectStartDate")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                ManagerName = reader.GetString(reader.GetOrdinal("ManagerName")),
                Allowance = reader.GetDecimal(reader.GetOrdinal("Allowance")),
                Bonus = reader.GetDecimal(reader.GetOrdinal("Bonus"))
            });
        }
        return items;
    }
}
