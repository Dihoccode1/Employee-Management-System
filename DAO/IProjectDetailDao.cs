namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IProjectDetailDao
{
    Task<List<ProjectDetail>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> InsertAsync(ProjectDetail item);
    Task UpdateAsync(ProjectDetail item);
    Task DeleteAsync(string id);
}
