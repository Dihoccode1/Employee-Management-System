namespace DTO.ProjectManagement.Tasks;

// DTO chỉ mang dữ liệu giữa GUI, BUS và DAO.
// Mang dữ liệu công việc dự án giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed class ProjectTaskDto
{
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public int Id { get; set; }
    public int ProjectDetailId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "";
    public string Priority { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime? CompletedDate { get; set; }
    public decimal EstimatedHours { get; set; }
    public decimal CompletionPercentage { get; set; }
    public string Status { get; set; } = "";
    public string Notes { get; set; } = "";

    // Các tên này chỉ dùng để hiển thị, không ghi vào bảng.
    public string ProjectName { get; set; } = "";

    // item: không được null
// Id: không âm, 0 là thêm mới
// Status: bắt buộc, tối đa 50 ký tự
// ProjectDetailId: phải lớn hơn 0
// Name: bắt buộc, tối đa 200 ký tự
// Description: tùy chọn, tối đa 2000 ký tự
// Type: tùy chọn, tối đa 100 ký tự
// Priority: tùy chọn, tối đa 50 ký tự
// Notes: tùy chọn, tối đa 2000 ký tự
// EstimatedHours: từ 0 đến 99999999.99, tối đa 2 chữ số thập phân
// CompletionPercentage: từ 0 đến 100, tối đa 2 chữ số thập phân
// Dates: Deadline không trước StartDate, CompletedDate không trước StartDate
// Id == 0 thì thêm mới, ngược lại thì cập nhật


// Tìm: id ,status ,name ,projectName , type,priority
}
