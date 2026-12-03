using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DAO;

// Hợp đồng đọc và ghi tham số dùng chung cho các dịch vụ nhân sự và tham số.
public interface IThamSoHeThongDAO
{
    // TƯ DUY: Trả về danh sách bản ghi đã lưu.
    Task<List<ThamSoHeThong>> LayDanhSachAsync(CancellationToken huy_ma_hieu = default);
    // TƯ DUY: Nhận mã và trả về bản ghi tương ứng hoặc giá trị rỗng.
    Task<ThamSoHeThong?> LayTheoMaAsync(string ma, CancellationToken huy_ma_hieu = default);
    // TƯ DUY: Nhận mã và trả về true nếu bản ghi có mã này.
    Task<bool> TonTaiAsync(string ma, CancellationToken huy_ma_hieu = default);
    // TƯ DUY: Nhận hồ sơ để thêm bản ghi và trả về kết quả ghi.
    Task ThemAsync(ThamSoHeThong muc, CancellationToken huy_ma_hieu = default);
    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật bản ghi.
    Task SuaAsync(ThamSoHeThong muc, CancellationToken huy_ma_hieu = default);
    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    Task XoaAsync(string ma, CancellationToken huy_ma_hieu = default);
}
