namespace DAO;

// Cho phép BUS dùng DAO thật hoặc DAO giả khi kiểm thử.
public interface IAssignmentDAO
{
    Task<List<Assignment>> GetAllAsync();
    Task<string> GetNextIdPreviewAsync();
    Task<string> AddAsync(Assignment item);
    Task UpdateAsync(Assignment item);
    Task DeleteAsync(string id);
}
