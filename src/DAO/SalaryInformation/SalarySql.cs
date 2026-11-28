using System.Data;
using DAO.Infrastructure;
using Microsoft.Data.SqlClient;

namespace DAO.SalaryInformation;

// Chỉ nhận câu SQL cố định từ DAO. Mọi giá trị người dùng đều truyền bằng tham số.
// Đọc hoặc ghi dữ liệu lương và chấm công cho các DAO nhóm SalaryInformation. MyConnection.cs cung cấp kết nối.
internal sealed class SalarySql
{
    private readonly MyConnection _connectionFactory;

    // TƯ DUY: Nhận đối tượng tạo kết nối để khởi tạo lớp truy cập dữ liệu.
    public SalarySql(MyConnection connection_factory)
    {
        // Bước 1: Lưu nguồn tạo kết nối để dùng cho từng truy vấn.
        _connectionFactory = connection_factory;
    }

    // TƯ DUY: Nhận thông tin câu truy vấn và trả về các dòng kết quả.
    public async Task<List<T>> ReadAsync<T>(string sql, Func<SqlDataReader, T> read_item,
        Action<SqlCommand>? bind = null)
    {
        // Bước 1: Dùng kết nối riêng và đọc tuần tự các dòng SQL trả về.
        var items = new List<T>();
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(read_item(reader));

        return items;
    }

    // TƯ DUY: Nhận dữ liệu bản ghi, trả về kết quả lưu hoặc báo lỗi.
    public async Task<int> SaveAsync(string sql, Action<SqlCommand> bind)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        bind(command);

        try
        {
            if (await command.ExecuteScalarAsync() is int saved_id)
                return saved_id;

            throw new InvalidOperationException("Bản ghi đã thay đổi. Hãy tải lại danh sách.");
        }
        catch (SqlException exception)
        {
            throw SqlParameterHelper.CreateWriteException(exception);
        }
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa bản ghi.
    public async Task DeleteAsync(string sql, int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        try
        {
            if (await command.ExecuteNonQueryAsync() == 0)
                throw new InvalidOperationException("Không tìm thấy bản ghi cần xóa.");
        }
        catch (SqlException exception) when (exception.Number == 547)
        {
            throw new InvalidOperationException("Không thể xóa vì vẫn còn dữ liệu liên quan.", exception);
        }
    }
}
