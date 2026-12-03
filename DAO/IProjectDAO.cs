namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectDAO
{
    Task<List<Project>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> AddAsync(Project item);
    Task UpdateAsync(Project item);
    Task DeleteAsync(string id);
}
