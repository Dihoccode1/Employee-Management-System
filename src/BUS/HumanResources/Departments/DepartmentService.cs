using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAO.HumanResources.Departments;
using DTO.HumanResources.Departments;

namespace BUS.HumanResources.Departments;

// Xử lý nghiệp vụ phòng ban cho DepartmentForm.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class DepartmentService
{
    private readonly DepartmentDao _dataAccess;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo service.
    public DepartmentService(DepartmentDao dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _dataAccess = dao;
    }

    // TƯ DUY: Trả về danh sách phòng ban đã lưu.
    public Task<List<DepartmentDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _dataAccess.GetAllAsync(cancellation_token);
    }

    // TƯ DUY: Nhận hồ sơ để thêm phòng ban và trả về kết quả ghi.
    public async Task<string> AddAsync(DepartmentDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        ValidateAndNormalize(item);
        if (await _dataAccess.ExistsAsync(item.Code, cancellation_token))
            throw new InvalidOperationException($"Mã phòng ban '{item.Code}' đã tồn tại. Vui lòng nhập mã khác.");

        await _dataAccess.InsertAsync(item, cancellation_token);
        return item.Code;
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật phòng ban.
    public async Task<string> UpdateAsync(DepartmentDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        ValidateAndNormalize(item);
        if (!await _dataAccess.ExistsAsync(item.Code, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy phòng ban '{item.Code}' để cập nhật.");

        await _dataAccess.UpdateAsync(item, cancellation_token);
        return item.Code;
    }

    // TƯ DUY: Nhận dữ liệu phòng ban, trả về kết quả lưu hoặc báo lỗi.
    public Task<string> SaveAsync(DepartmentDto item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa phòng ban.
    public Task DeleteAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Vui lòng chọn mã phòng ban cần xóa.");
        return _dataAccess.DeleteAsync(code.Trim(), cancellation_token);
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các phòng ban phù hợp.
    public ArrayList Search(ArrayList source, string? term)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? obj in source)
        {
            if (obj is not DepartmentDto item)
                continue;

            if (keyword.Length == 0
                || item.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }

    // TƯ DUY: Nhận hồ sơ phòng ban, chuẩn hóa và báo lỗi nếu vi phạm quy tắc.
    private static void ValidateAndNormalize(DepartmentDto item)
    {
        // Bước 1: Chuẩn hóa các trường trước khi kiểm tra các giới hạn.
        ArgumentNullException.ThrowIfNull(item);
        item.Code = item.Code?.Trim() ?? string.Empty;
        item.Name = item.Name?.Trim() ?? string.Empty;
        item.Description = item.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(item.Code) || item.Code.Length > 20)
            throw new ArgumentException("Mã phòng ban bắt buộc và tối đa 20 ký tự.");
        if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 100)
            throw new ArgumentException("Tên phòng ban bắt buộc và tối đa 100 ký tự.");
        if (item.Description.Length > 500)
            throw new ArgumentException("Mô tả phòng ban tối đa 500 ký tự.");
    }
}
