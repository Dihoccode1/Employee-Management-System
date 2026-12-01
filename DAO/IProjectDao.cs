namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectDao
{
    Task<List<Project>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> InsertAsync(Project item);
    Task UpdateAsync(Project item);
    Task DeleteAsync(string id);
}
