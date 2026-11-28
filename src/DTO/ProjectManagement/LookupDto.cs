namespace DTO.ProjectManagement;

// Dữ liệu nhỏ dùng cho ô chọn phòng ban và nhân viên.
// Mang Id và nhãn hiển thị từ DAO sang danh sách lựa chọn trên WinForms.
public sealed class LookupDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
