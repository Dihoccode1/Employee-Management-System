using System.Collections;
using BUS.Common;
using DAO;
using DTO.SalaryInformation.AttendanceStatuses;

namespace BUS;

// BUS riêng kiểm tra dữ liệu trạng thái trước khi gọi DAO.
public sealed class AttendanceStatusService(AttendanceStatusDao status_dao)
{
    // TƯ DUY: Trả về danh sách trạng thái chấm công.
    public Task<List<AttendanceStatusDto>> GetAllAsync()
    {
        // Bước 1: Lấy các trạng thái đã lưu từ DAO.
        return status_dao.GetAllAsync();
    }

    // TƯ DUY: Nhận trạng thái và trả về Id đã lưu nếu dữ liệu hợp lệ.
    public Task<int> SaveAsync(AttendanceStatusDto status)
    {
        // Bước 1: Kiểm tra Id, tên và mô tả trước khi gọi DAO.
        if (status.Id < 0)
            throw new ArgumentException("Mã trạng thái không hợp lệ.");

        string status_name = status.AttendanceStatus.Trim();
        string description = status.Description.Trim();
        if (status_name.Length == 0 || status_name.Length > 50)
            throw new ArgumentException("Tên trạng thái phải có từ 1 đến 50 ký tự.");
        if (description.Length > 500)
            throw new ArgumentException("Mô tả tối đa 500 ký tự.");

        return status_dao.SaveAsync(status.Id, status_name, description);
    }

    // TƯ DUY: Nhận Id trạng thái, trả về tác vụ xóa.
    public Task DeleteAsync(int status_id)
    {
        // Bước 1: Chỉ yêu cầu DAO xóa khi có Id hợp lệ.
        if (status_id <= 0)
            throw new ArgumentException("Hãy chọn trạng thái cần xóa.");

        return status_dao.DeleteAsync(status_id);
    }

    // TƯ DUY: Nhận danh sách trạng thái và từ khóa, trả về các trạng thái khớp.
    public List<AttendanceStatusDto> Search(ArrayList source, string keyword)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu từ khóa trước khi so sánh.
        string term = keyword.Trim();
        ArgumentNullException.ThrowIfNull(source, "source");
        List<AttendanceStatusDto> matches = new List<AttendanceStatusDto>();

        // Bước 2: Thêm trạng thái nếu tên hoặc mô tả chứa từ khóa.
        foreach (AttendanceStatusDto status in source)
        {
            if (status.AttendanceStatus.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                status.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(status);
            }
        }

        return matches;
    }
}
