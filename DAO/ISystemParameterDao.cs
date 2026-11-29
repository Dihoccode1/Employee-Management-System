using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DAO;

// Hợp đồng đọc và ghi tham số dùng chung cho các service nhân sự và tham số.
public interface ISystemParameterDao
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<SystemParameter>> GetAllAsync(CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận mã và trả về bản ghi tương ứng hoặc giá trị rỗng.
    Task<SystemParameter?> GetByCodeAsync(string code, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận mã và trả về true nếu bản ghi có mã này.
    Task<bool> ExistsAsync(string code, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task InsertAsync(SystemParameter item, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task UpdateAsync(SystemParameter item, CancellationToken cancellation_token = default);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task DeleteAsync(string code, CancellationToken cancellation_token = default);
}
