using System.Collections;
using DAO.ProjectManagement.Assignments;
using DTO.ProjectManagement.Assignments;

namespace BUS.ProjectManagement.Assignments;

// Kiểm tra phân công cho AssignmentForm.cs và gọi DAO để đọc, ghi.
public sealed class AssignmentService
{
    private readonly IAssignmentDao _dao;

    // TƯ DUY: Nhận DAO để khởi tạo xử lý phân công.
    public AssignmentService(IAssignmentDao dao)
    {
        // Bước 1: Giữ DAO để dùng chung cho các thao tác đọc và ghi phân công.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách phân công đã lưu.
    public Task<List<AssignmentDto>> GetAllAsync()
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _dao.GetAllAsync();
    }

    // TƯ DUY: Nhận dữ liệu phân công, trả về kết quả lưu hoặc báo lỗi.
    public async Task<int> SaveAsync(AssignmentDto item)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        ProjectValidation.PositiveId(item.TaskId, "công việc");
        ProjectValidation.PositiveId(item.EmployeeId, "nhân viên");
        item.Notes = ProjectValidation.OptionalText(item.Notes, "ghi chú", 2000);
        ProjectValidation.Number(item.CompletionPercentage, "Tiến độ", 100);
        ProjectValidation.Number(item.ContributionScore, "Điểm đóng góp", 100);
        ProjectValidation.Dates(item.StartDate, item.Deadline, item.CompletedDate);

        // Mã bằng 0 nghĩa là thêm mới; mã lớn hơn 0 nghĩa là cập nhật.
        if (item.Id == 0)
            return await _dao.InsertAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phân công.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các phân công phù hợp.
    public List<AssignmentDto> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        keyword = keyword.Trim();
        var result = new List<AssignmentDto>();
        foreach (AssignmentDto item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.TaskName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.EmployeeName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ProjectName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }
}
