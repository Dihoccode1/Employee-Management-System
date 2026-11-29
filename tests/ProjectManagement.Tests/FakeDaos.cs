using DAO;

namespace ProjectManagement.Tests;

// DAO giả chỉ dùng để kiểm tra BUS, không cần kết nối SQL Server.
internal sealed class FakeProjectDao : IProjectDao
{
    public int WriteCount { get; private set; }
    public Task<List<Project>> GetAllAsync() => Task.FromResult(new List<Project>());
    public Task<int> InsertAsync(Project item) { WriteCount++; return Task.FromResult(7); }
    public Task UpdateAsync(Project item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(int id) { WriteCount++; return Task.CompletedTask; }
}

internal sealed class FakeProjectDetailDao : IProjectDetailDao
{
    public int WriteCount { get; private set; }
    public Task<List<ProjectDetail>> GetAllAsync() => Task.FromResult(new List<ProjectDetail>());
    public Task<int> InsertAsync(ProjectDetail item) { WriteCount++; return Task.FromResult(7); }
    public Task UpdateAsync(ProjectDetail item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(int id) { WriteCount++; return Task.CompletedTask; }
}

internal sealed class FakeProjectTaskDao : IProjectTaskDao
{
    public int WriteCount { get; private set; }
    public Task<List<ProjectTask>> GetAllAsync() => Task.FromResult(new List<ProjectTask>());
    public Task<int> InsertAsync(ProjectTask item) { WriteCount++; return Task.FromResult(7); }
    public Task UpdateAsync(ProjectTask item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(int id) { WriteCount++; return Task.CompletedTask; }
}

internal sealed class FakeAssignmentDao : IAssignmentDao
{
    public int WriteCount { get; private set; }
    public Task<List<Assignment>> GetAllAsync() => Task.FromResult(new List<Assignment>());
    public Task<int> InsertAsync(Assignment item) { WriteCount++; return Task.FromResult(7); }
    public Task UpdateAsync(Assignment item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(int id) { WriteCount++; return Task.CompletedTask; }
}
