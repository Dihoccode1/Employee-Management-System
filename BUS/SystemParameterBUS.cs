using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DAO;

namespace BUS;

/// <summary>Nghiệp vụ quản lý tham số hệ thống: kiểm tra kiểu dữ liệu, miền giá trị và tìm kiếm trên ArrayList.</summary>
// Xử lý nghiệp vụ tham số hệ thống cho ManHinhThamSoHeThong.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class SystemParameterBUS
{
    private readonly ISystemParameterDAO _data_access;

    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo dịch vụ.
    public SystemParameterBUS(ISystemParameterDAO dao)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _data_access = dao;
    }

    private static readonly string[] _allowed_types = ["INT", "DECIMAL", "STRING"];

    // TƯ DUY: Trả về danh sách tham số hệ thống đã lưu.
    public Task<List<SystemParameter>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _data_access.GetAllAsync(cancellation_token);
    }

    // TƯ DUY: Nhận mã và trả về tham số hệ thống tương ứng hoặc giá trị rỗng.
    public Task<SystemParameter?> GetByCodeAsync(string id, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã đã truyền để xác định bản ghi cần lấy.
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Mã tham số không được để trống.");
        return _data_access.GetByCodeAsync(id.Trim().ToUpperInvariant(), cancellation_token);
    }

    // TƯ DUY: Nhận hồ sơ để thêm tham số hệ thống và trả về kết quả ghi.
    public async Task<string> AddAsync(SystemParameter item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        ValidateAndNormalize(item);
        if (await _data_access.ExistsAsync(item.Id, cancellation_token))
            throw new InvalidOperationException($"Mã tham số '{item.Id}' đã tồn tại trong hệ thống.");

        await _data_access.AddAsync(item, cancellation_token);
        return item.Id;
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật tham số hệ thống.
    public async Task<string> UpdateAsync(SystemParameter item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        ValidateAndNormalize(item);
        if (!await _data_access.ExistsAsync(item.Id, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy tham số '{item.Id}' để cập nhật.");

        await _data_access.UpdateAsync(item, cancellation_token);
        return item.Id;
    }

    // TƯ DUY: Nhận dữ liệu tham số hệ thống, trả về kết quả lưu hoặc báo lỗi.
    public Task<string> SaveAsync(SystemParameter item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa tham số hệ thống.
    public Task DeleteAsync(string id, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Vui lòng chọn mã tham số cần xóa.");
        return _data_access.DeleteAsync(id.Trim().ToUpperInvariant(), cancellation_token);
    }

    /// <summary>Đọc giá trị số thập phân của tham số từ CSDL để sử dụng tại các màn hình nghiệp vụ.</summary>
    // TƯ DUY: Nhận mã tham số và giá trị dự phòng, trả về tham số dưới dạng số.
    public async Task<decimal> GetDecimalValueAsync(string id, decimal default_value, CancellationToken cancellation_token = default)
    {
        // Bước 1: Tìm cấu hình rồi dùng giá trị dự phòng khi thiếu hoặc không đọc được.
        SystemParameter? args = await _data_access.GetByCodeAsync(id.Trim().ToUpperInvariant(), cancellation_token);
        if (args is null)
            return default_value;

        return TryParseDecimal(args.Value, out decimal parsed_value) ? parsed_value : default_value;
    }

    /// <summary>Đọc giá trị số nguyên của tham số từ CSDL (ví dụ: STANDARD_WORK_DAYS).</summary>
    // TƯ DUY: Nhận mã tham số và giá trị dự phòng, trả về tham số dưới dạng số.
    public async Task<int> GetIntValueAsync(string id, int default_value, CancellationToken cancellation_token = default)
    {
        // Bước 1: Tìm cấu hình rồi dùng giá trị dự phòng khi thiếu hoặc không đọc được.
        SystemParameter? args = await _data_access.GetByCodeAsync(id.Trim().ToUpperInvariant(), cancellation_token);
        if (args is null)
            return default_value;

        return int.TryParse(args.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed_value)
            ? parsed_value
            : default_value;
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các tham số hệ thống phù hợp.
    public ArrayList Search(ArrayList source, string? term)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? instance in source)
        {
            if (instance is not SystemParameter item)
                continue;

            if (keyword.Length == 0
                || item.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Value.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }

    // TƯ DUY: Nhận hồ sơ tham số hệ thống, chuẩn hóa và báo lỗi nếu vi phạm quy tắc.
    private static void ValidateAndNormalize(SystemParameter item)
    {
        // Bước 1: Chuẩn hóa các trường trước khi kiểm tra các giới hạn.
        ArgumentNullException.ThrowIfNull(item);

        item.Id = (item.Id?.Trim() ?? string.Empty).ToUpperInvariant();
        item.Name = item.Name?.Trim() ?? string.Empty;
        item.Value = item.Value?.Trim() ?? string.Empty;
        item.ValueType = (item.ValueType?.Trim() ?? "DECIMAL").ToUpperInvariant();
        item.Description = item.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(item.Id) || item.Id.Length > 50)
            throw new ArgumentException("Mã tham số bắt buộc nhập và tối đa 50 ký tự.");
        if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 150)
            throw new ArgumentException("Tên tham số bắt buộc nhập và tối đa 150 ký tự.");
        if (string.IsNullOrWhiteSpace(item.Value) || item.Value.Length > 200)
            throw new ArgumentException("Giá trị tham số bắt buộc nhập và tối đa 200 ký tự.");
        if (!_allowed_types.Contains(item.ValueType))
            throw new ArgumentException("Kiểu dữ liệu chỉ hỗ trợ INT, DECIMAL hoặc STRING.");
        if (item.MinValue.HasValue && item.MaxValue.HasValue && item.MinValue.Value > item.MaxValue.Value)
            throw new ArgumentException("Giá trị tối thiểu không được lớn hơn giá trị tối đa.");
        if (item.Description.Length > 500)
            throw new ArgumentException("Mô tả tham số tối đa 500 ký tự.");

        ValidateTypedValue(item);
    }

    // TƯ DUY: Nhận tham số đã chuẩn hóa, kiểm tra và định dạng lại giá trị số.
    private static void ValidateTypedValue(SystemParameter item)
    {
        // Bước 1: Dùng cách đọc số riêng cho INT và DECIMAL rồi kiểm tra giới hạn.
        // Kiểm tra kiểu dữ liệu và miền giá trị [ToiThieuGiaTri, ToiDaGiaTri] ngay ở BUS.
        if (item.ValueType == "INT")
        {
            if (!int.TryParse(item.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int int_value))
                throw new ArgumentException($"Tham số '{item.Id}' yêu cầu kiểu số nguyên (INT).");

            ValidateRange(item.Id, int_value, item.MinValue, item.MaxValue);
            item.Value = int_value.ToString(CultureInfo.InvariantCulture);
        }
        else if (item.ValueType == "DECIMAL")
        {
            if (!TryParseDecimal(item.Value, out decimal dec_value))
                throw new ArgumentException($"Tham số '{item.Id}' yêu cầu kiểu số (DECIMAL).");

            ValidateRange(item.Id, dec_value, item.MinValue, item.MaxValue);
            item.Value = dec_value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }

    // TƯ DUY: Nhận tên tham số, giá trị và hai giới hạn để kiểm tra phạm vi.
    private static void ValidateRange(string id, decimal value, decimal? min_value, decimal? max_value)
    {
        // Bước 1: So sánh riêng từng giới hạn đã được khai báo.
        if (min_value.HasValue && value < min_value.Value)
            throw new ArgumentException($"Giá trị tham số '{id}' phải lớn hơn hoặc bằng {min_value.Value:N0}.");
        if (max_value.HasValue && value > max_value.Value)
            throw new ArgumentException($"Giá trị tham số '{id}' phải nhỏ hơn hoặc bằng {max_value.Value:N0}.");
    }

    // TƯ DUY: Nhận nội dung ô để đọc thành số thập phân.
    private static bool TryParseDecimal(string raw_value, out decimal result)
    {
        // Bước 1: Bỏ khoảng trắng và thử định dạng số mà màn hình hỗ trợ.
        string normalized = raw_value.Trim().Replace(" ", string.Empty);
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out result)
               || decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.CurrentCulture, out result);
    }
}
