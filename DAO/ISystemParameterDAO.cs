using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DAO;

// Hợp đồng đọc và ghi tham số dùng chung cho các dịch vụ nhân sự và tham số.
public interface ISystemParameterDAO
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<SystemParameter>> GetAllAsync(CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận mã và trả về bản ghi tương ứng hoặc giá trị rỗng.
    Task<SystemParameter?> GetByCodeAsync(string id, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận mã và trả về true nếu bản ghi có mã này.
    Task<bool> ExistsAsync(string id, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task AddAsync(SystemParameter item, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(SystemParameter item, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(string id, CancellationToken cancellation_token = default);
}
