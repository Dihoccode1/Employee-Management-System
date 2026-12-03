using Microsoft.Data.SqlClient;

namespace DAO;

// Lưu chuỗi kết nối SQL Server và tạo kết nối mới cho các DAO như NhanVienDAO.cs.
// Mỗi DAO tự mở và giải phóng kết nối khi thực hiện truy vấn.
public sealed class MyConnection
{
    private readonly string _connection_string;

    // TƯ DUY: Nhận chuỗi kết nối để khởi tạo đối tượng tạo kết nối cho các DAO.
    public MyConnection(string connection_string)
    {
        // Bước 1: Lưu chuỗi kết nối để dùng lại mỗi khi DAO cần một kết nối mới.
        _connection_string = connection_string;
    }

    // TƯ DUY: Dùng chuỗi đã lưu và trả về một kết nối SQL Server mới ở trạng thái đóng.
    public SqlConnection CreateConnection()
    {
        // Bước 1: Tạo kết nối riêng để DAO mở khi cần thực hiện truy vấn.
        return new SqlConnection(_connection_string);
    }
}
