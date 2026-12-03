using System.Collections.Generic;

namespace DAO;

// Lưu kết quả nhập nhân viên từ tệp Excel (.xls). NhapXuatNhanVienExcelBUS.cs cập nhật
// số dòng và danh sách lỗi, rồi ManHinhNhanVien.cs dùng kết quả để thông báo cho người dùng.
public sealed class EmployeeImportResult
{
    [System.Text.Json.Serialization.JsonPropertyName("totalRows")]
    // Số dòng dữ liệu dịch vụ đã đưa vào kiểm tra, kể cả dòng có lỗi.
    // Dòng tiêu đề và dòng trống được bỏ qua. Bộ đếm bắt đầu từ 0.
    public int TotalRows { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("importedCount")]

    // Số nhân viên dịch vụ đã lưu thành công. Bộ đếm bắt đầu từ 0.
    public int ImportedCount { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("errors")]

    // Danh sách bắt đầu rỗng. Dịch vụ thêm thông báo vào đây khi phát hiện lỗi.
    public List<string> Errors { get; } = new List<string>();
    [System.Text.Json.Serialization.JsonPropertyName("hasErrors")]

    // TƯ DUY: Đọc danh sách lỗi của kết quả này và trả về true khi có ít nhất một lỗi.
    public bool HasErrors
    {
        get
        {
            // Bước 1: Đọc số lỗi hiện tại để kết quả phản ánh cả khi danh sách thay đổi.
            return Errors.Count > 0;
        }
    }
}
