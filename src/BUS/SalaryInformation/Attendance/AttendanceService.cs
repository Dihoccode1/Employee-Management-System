using System.Collections;
using DAO.SalaryInformation.Attendance;
using DTO.SalaryInformation.Attendance;
using DTO.SalaryInformation.AttendanceStatuses;

namespace BUS.SalaryInformation.Attendance;

// Xử lý nghiệp vụ chấm công cho AttendanceForm.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class AttendanceService
{
    private readonly AttendanceDao _dataAccess;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo service.
    public AttendanceService(AttendanceDao attendance_dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _dataAccess = attendance_dao;
    }

    // TƯ DUY: Trả về danh sách trạng thái chấm công.
    public Task<List<AttendanceStatusDto>> GetStatusesAsync()
    {
        // Bước 1: Lấy các trạng thái đã lưu từ DAO.
        return _dataAccess.GetStatusesAsync();
    }

    // TƯ DUY: Trả về danh sách bản ghi chấm công.
    public Task<List<AttendanceDto>> GetRecordsAsync()
    {
        // Bước 1: Lấy các bản ghi đã lưu từ DAO.
        return _dataAccess.GetRecordsAsync();
    }

    // TƯ DUY: Nhận trạng thái và trả về Id đã lưu nếu dữ liệu hợp lệ.
    public Task<int> SaveStatusAsync(AttendanceStatusDto status)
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

        return _dataAccess.SaveStatusAsync(status.Id, status_name, description);
    }

    // TƯ DUY: Nhận bản ghi chấm công, trả về Id sau khi lưu.
    public Task<int> SaveRecordAsync(AttendanceDto record)
    {
        // Bước 1: Kiểm tra nhân viên, trạng thái và thời gian chấm công.
        if (record.Id < 0 || record.EmployeeId <= 0 || record.AttendanceStatusId <= 0)
            throw new ArgumentException("Hãy chọn nhân viên và trạng thái chấm công.");
        if (record.WorkDate == default)
            throw new ArgumentException("Ngày chấm công không hợp lệ.");

        // Kiểu TIME của SQL Server chỉ lưu thời điểm trong một ngày.
        if (record.CheckIn < TimeSpan.Zero || record.CheckIn >= TimeSpan.FromDays(1) ||
            record.CheckOut < TimeSpan.Zero || record.CheckOut >= TimeSpan.FromDays(1))
            throw new ArgumentException("Giờ vào và giờ ra phải nằm trong ngày.");

        return _dataAccess.SaveRecordAsync(record);
    }

    // TƯ DUY: Nhận Id trạng thái, trả về tác vụ xóa.
    public Task DeleteStatusAsync(int status_id)
    {
        // Bước 1: Chỉ yêu cầu DAO xóa khi có Id hợp lệ.
        if (status_id <= 0)
            throw new ArgumentException("Hãy chọn trạng thái cần xóa.");

        return _dataAccess.DeleteStatusAsync(status_id);
    }

    // TƯ DUY: Nhận Id bản ghi, trả về tác vụ xóa.
    public Task DeleteRecordAsync(int record_id)
    {
        // Bước 1: Chỉ yêu cầu DAO xóa khi có Id hợp lệ.
        if (record_id <= 0)
            throw new ArgumentException("Hãy chọn bản ghi chấm công cần xóa.");

        return _dataAccess.DeleteRecordAsync(record_id);
    }

    // TƯ DUY: Nhận danh sách trạng thái và từ khóa, trả về các trạng thái khớp.
    public List<AttendanceStatusDto> SearchStatuses(ArrayList source, string keyword)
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

    // TƯ DUY: Nhận danh sách bản ghi, trạng thái và từ khóa, trả về các bản ghi khớp.
    public List<AttendanceDto> SearchRecords(ArrayList source, int status_id, string keyword)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu và chuẩn bị nơi lưu kết quả.
        string term = keyword.Trim();
        ArgumentNullException.ThrowIfNull(source, "source");
        List<AttendanceDto> matches = new List<AttendanceDto>();

        // Bước 2: Trong trạng thái đã chọn, tìm theo mã, tên hoặc ngày làm.
        foreach (AttendanceDto record in source)
        {
            if (record.AttendanceStatusId == status_id &&
                (record.EmployeeCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 record.EmployeeName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 record.WorkDate.ToString("dd/MM/yyyy").Contains(term, StringComparison.Ordinal)))
            {
                matches.Add(record);
            }
        }

        return matches;
    }
}
