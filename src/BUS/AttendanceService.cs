using System.Collections;
using BUS.Common;
using DAO;
using DTO.SalaryInformation.Attendance;

namespace BUS;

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

    // TƯ DUY: Trả về danh sách bản ghi chấm công.
    public Task<List<AttendanceDto>> GetAllAsync()
    {
        // Bước 1: Lấy các bản ghi đã lưu từ DAO.
        return _dataAccess.GetAllAsync();
    }

    // TƯ DUY: Nhận bản ghi chấm công, trả về Id sau khi lưu.
    public Task<int> SaveAsync(AttendanceDto record)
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

        return _dataAccess.SaveAsync(record);
    }

    // TƯ DUY: Nhận Id bản ghi, trả về tác vụ xóa.
    public Task DeleteAsync(int record_id)
    {
        // Bước 1: Chỉ yêu cầu DAO xóa khi có Id hợp lệ.
        if (record_id <= 0)
            throw new ArgumentException("Hãy chọn bản ghi chấm công cần xóa.");

        return _dataAccess.DeleteAsync(record_id);
    }

    // TƯ DUY: Nhận danh sách bản ghi, trạng thái và từ khóa, trả về các bản ghi khớp.
    public List<AttendanceDto> Search(ArrayList source, int status_id, string keyword)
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
