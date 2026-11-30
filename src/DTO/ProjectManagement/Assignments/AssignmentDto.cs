namespace DTO.ProjectManagement.Assignments;

// DTO chỉ mang dữ liệu giữa GUI, BUS và DAO.
// Mang dữ liệu phân công giữa lớp nghiệp vụ và lớp truy cập dữ liệu hoặc giao diện.
public sealed class AssignmentDto
{
    // Mã do SQL Server tự sinh, người dùng không nhập.
    public int Id { get; set; }
    public int TaskId { get; set; }
    public int EmployeeId { get; set; }
    public DateTime AssignedDate { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime? CompletedDate { get; set; }
    public decimal CompletionPercentage { get; set; }
    public decimal ContributionScore { get; set; }
    public string Status { get; set; } = "";
    public string Notes { get; set; } = "";

    // Các mã/tên này dùng để đồng bộ tra cứu và hiển thị, không ghi vào bảng.
    public string TaskName { get; set; } = "";
    public string EmployeeCode { get; set; } = "";
    public string EmployeeName { get; set; } = "";
    public string ProjectName { get; set; } = "";

    // AssignmentDto: kiểm tra item khác null, 
    // Id không âm, Status bắt buộc ≤50 ký tự, 
    // TaskId và EmployeeId >0, 
    // Notes tùy chọn ≤500 ký tự,
    //  CompletionPercentage và ContributionScore từ 0–100 tối đa 2 số lẻ;
    //  Id == 0 thì thêm mới, còn lại thì cập nhật.

    // tìm : id,status,taskName ,employeeName, projectName
}
