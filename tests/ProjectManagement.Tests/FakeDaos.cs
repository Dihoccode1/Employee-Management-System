using DAO;

namespace ProjectManagement.Tests;

// DAO giả chỉ dùng để kiểm tra BUS, không cần kết nối SQL Server.
internal sealed class FakeProjectDao : IProjectDao
{
    public Task<string> GetNextIdPreviewAsync() => Task.FromResult("DA007");
    public int WriteCount { get; private set; }
    public Task<List<Project>> GetAllAsync() => Task.FromResult(new List<Project>());
    public Task<string> InsertAsync(Project item) { WriteCount++; return Task.FromResult("7"); }
    public Task UpdateAsync(Project item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(string id) { WriteCount++; return Task.CompletedTask; }
}

internal sealed class FakeProjectDetailDao : IProjectDetailDao
{
    public Task<string> GetNextIdPreviewAsync() => Task.FromResult("CTDA007");
    public int WriteCount { get; private set; }
    public Task<List<ProjectDetail>> GetAllAsync() => Task.FromResult(new List<ProjectDetail>());
    public Task<string> InsertAsync(ProjectDetail item) { WriteCount++; return Task.FromResult("7"); }
    public Task UpdateAsync(ProjectDetail item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(string id) { WriteCount++; return Task.CompletedTask; }
}

internal sealed class FakeProjectTaskDao : IProjectTaskDao
{
    public Task<string> GetNextIdPreviewAsync() => Task.FromResult("CVIEC007");
    public int WriteCount { get; private set; }
    public Task<List<ProjectTask>> GetAllAsync() => Task.FromResult(new List<ProjectTask>());
    public Task<string> InsertAsync(ProjectTask item) { WriteCount++; return Task.FromResult("7"); }
    public Task UpdateAsync(ProjectTask item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(string id) { WriteCount++; return Task.CompletedTask; }
}

internal sealed class FakeAssignmentDao : IAssignmentDao
{
    public Task<string> GetNextIdPreviewAsync() => Task.FromResult("PC007");
    public int WriteCount { get; private set; }
    public Task<List<Assignment>> GetAllAsync() => Task.FromResult(new List<Assignment>());
    public Task<string> InsertAsync(Assignment item) { WriteCount++; return Task.FromResult("7"); }
    public Task UpdateAsync(Assignment item) { WriteCount++; return Task.CompletedTask; }
    public Task DeleteAsync(string id) { WriteCount++; return Task.CompletedTask; }
}
