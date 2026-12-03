using DAO;

namespace BUS;

// Cung cấp danh sách lựa chọn từ TraCuuDuAnDAO.cs cho các màn hình dự án.
public sealed class TraCuuDuAnBUS
{
    private readonly TraCuuDuAnDAO _dao;

    // TƯ DUY: Nhận DAO tra cứu để khởi tạo danh sách lựa chọn dự án.
    public TraCuuDuAnBUS(TraCuuDuAnDAO dao)
    {
        // Bước 1: Giữ DAO để lấy phòng ban và nhân viên theo yêu cầu.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<MucTraCuu>> LayPhongBanAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _dao.LayPhongBanAsync();
    }

    // TƯ DUY: Trả về danh sách nguồn phục vụ chọn dữ liệu hoặc thống kê.
    public Task<List<MucTraCuu>> LayNhanVienAsync()
    {
        // Bước 1: Lấy danh sách theo đúng thứ tự mà màn hình sử dụng.
        return _dao.LayNhanVienAsync();
    }
}
