namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectDAO
{
    Task<List<ProjectMember>> GetMembersAsync(string project_id) => Task.FromResult(new List<ProjectMember>());
    Task<List<ProjectTask>> GetTasksAsync(string project_id) => Task.FromResult(new List<ProjectTask>());
    Task<List<Project>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> AddAsync(Project item);
    Task UpdateAsync(Project item);
    Task DeleteAsync(string id);
}
