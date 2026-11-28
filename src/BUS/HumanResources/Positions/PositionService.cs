using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DAO.HumanResources.Positions;
using DTO.HumanResources.Positions;

namespace BUS.HumanResources.Positions;

// Xử lý nghiệp vụ chức vụ cho PositionForm.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class PositionService
{
    private readonly PositionDao _dataAccess;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo service.
    public PositionService(PositionDao dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _dataAccess = dao;
    }

    // TƯ DUY: Trả về danh sách chức vụ đã lưu.
    public Task<List<PositionDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _dataAccess.GetAllAsync(cancellation_token);
    }

    // TƯ DUY: Nhận hồ sơ để thêm chức vụ và trả về kết quả ghi.
    public async Task<string> AddAsync(PositionDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        ValidateAndNormalize(item);
        if (await _dataAccess.ExistsAsync(item.Code, cancellation_token))
            throw new InvalidOperationException($"Mã chức vụ '{item.Code}' đã tồn tại. Vui lòng nhập mã khác.");

        await _dataAccess.InsertAsync(item, cancellation_token);
        return item.Code;
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật chức vụ.
    public async Task<string> UpdateAsync(PositionDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        ValidateAndNormalize(item);
        if (!await _dataAccess.ExistsAsync(item.Code, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy chức vụ '{item.Code}' để cập nhật.");

        await _dataAccess.UpdateAsync(item, cancellation_token);
        return item.Code;
    }

    // TƯ DUY: Nhận dữ liệu chức vụ, trả về kết quả lưu hoặc báo lỗi.
    public Task<string> SaveAsync(PositionDto item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa chức vụ.
    public Task DeleteAsync(string code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Vui lòng chọn mã chức vụ cần xóa.");
        return _dataAccess.DeleteAsync(code.Trim(), cancellation_token);
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các chức vụ phù hợp.
    public ArrayList Search(ArrayList source, string? term)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? obj in source)
        {
            if (obj is not PositionDto item)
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

    // TƯ DUY: Nhận hồ sơ chức vụ, chuẩn hóa và báo lỗi nếu vi phạm quy tắc.
    private static void ValidateAndNormalize(PositionDto item)
    {
        // Bước 1: Chuẩn hóa các trường trước khi kiểm tra các giới hạn.
        ArgumentNullException.ThrowIfNull(item);
        item.Code = item.Code?.Trim() ?? string.Empty;
        item.Name = item.Name?.Trim() ?? string.Empty;
        item.Description = item.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(item.Code) || item.Code.Length > 20)
            throw new ArgumentException("Mã chức vụ bắt buộc và tối đa 20 ký tự.");
        if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 100)
            throw new ArgumentException("Tên chức vụ bắt buộc và tối đa 100 ký tự.");
        if (item.Description.Length > 500)
            throw new ArgumentException("Mô tả chức vụ tối đa 500 ký tự.");
        if (item.AllowanceAmount < 0 || item.AllowanceAmount != decimal.Round(item.AllowanceAmount, 2))
            throw new ArgumentException("Phụ cấp chức vụ phải lớn hơn hoặc bằng 0 và tối đa 2 chữ số thập phân.");
    }
}
