namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectDetailDAO
{
    Task<List<ProjectDetail>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> AddAsync(ProjectDetail item);
    Task UpdateAsync(ProjectDetail item);
    Task DeleteAsync(string id);
}
