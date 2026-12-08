namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectTaskDAO
{
    Task<string> AddWithNewDetailAsync(string project_id,ProjectTask item) => throw new NotSupportedException();
    Task<List<ProjectTask>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> AddAsync(ProjectTask item);
    Task UpdateAsync(ProjectTask item);
    Task DeleteAsync(string id);
}
