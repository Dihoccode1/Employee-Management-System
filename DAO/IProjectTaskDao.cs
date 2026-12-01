namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectTaskDao
{
    Task<List<ProjectTask>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> InsertAsync(ProjectTask item);
    Task UpdateAsync(ProjectTask item);
    Task DeleteAsync(string id);
}
