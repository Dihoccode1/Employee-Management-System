using Microsoft.Data.SqlClient;
using System.Data;

namespace DAO.Infrastructure;

// Tạo tham số số và thông báo lỗi chuẩn cho các DAO dự án và lương.
internal static class SqlParameterHelper
{
    // TƯ DUY: Nhận lệnh, tên tham số và số tiền, thêm tham số thập phân.
    public static void AddDecimal(SqlCommand command, string name, decimal value, byte precision)
    {
        // Bước 1: Cấu hình số chữ số và phần thập phân trước khi gán giá trị.
        var parameter = command.Parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = precision;
        parameter.Scale = 2;
        parameter.Value = value;
    }

    // TƯ DUY: Nhận ngoại lệ SQL và trả về lỗi phù hợp cho nơi gọi.
    public static InvalidOperationException CreateWriteException(SqlException exception)
    {
        // Bước 1: Dùng mã SQL để phân biệt trùng mã, vi phạm liên kết hoặc lỗi ghi khác.
        string message = exception.Number switch
        {
            547 => "Dữ liệu liên quan không còn tồn tại hoặc dữ liệu nhập vi phạm ràng buộc. Vui lòng tải lại và kiểm tra.",
            2601 or 2627 => "Dữ liệu bị trùng. Vui lòng kiểm tra lại.",
            _ => "Không thể lưu dữ liệu. Vui lòng kiểm tra kết nối SQL Server."
        };
        return new InvalidOperationException(message, exception);
    }
}
