using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DAO.HumanResources.Contracts;
using DAO.Settings;
using DTO.HumanResources.Contracts;
using DTO.Settings;

namespace BUS.HumanResources.Contracts;

/// <summary>Nghiệp vụ Hợp đồng lao động: tách thêm/sửa, kiểm tra lương tối thiểu và lọc theo nhân viên trên ArrayList.</summary>
// Xử lý nghiệp vụ hợp đồng cho ContractForm.cs, truy cập dữ liệu qua lớp DAO tương ứng.
public sealed class ContractService
{
    private readonly ContractDao _dataAccess;
    private readonly ISystemParameterDao? _systemParameterDao;
    // TƯ DUY: Nhận đối tượng truy cập dữ liệu để khởi tạo service.
    public ContractService(ContractDao dao, ISystemParameterDao? parameter_dao = null)
    {
        // Bước 1: Giữ DAO để các thao tác nghiệp vụ dùng chung.
        _dataAccess = dao;
        _systemParameterDao = parameter_dao;
    }

    // TƯ DUY: Trả về danh sách hợp đồng đã lưu.
    public Task<List<ContractDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Đọc dữ liệu từ nguồn hiện tại rồi chuyển cho nơi gọi.
        return _dataAccess.GetAllAsync(cancellation_token);
    }

    // TƯ DUY: Nhận hồ sơ để thêm hợp đồng và trả về kết quả ghi.
    public async Task<string> AddAsync(ContractDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn bị thuộc tính của hồ sơ mới trước khi ghi.
        ValidateAndNormalize(item);
        if (await _dataAccess.ExistsAsync(item.ContractCode, cancellation_token))
            throw new InvalidOperationException($"Mã hợp đồng '{item.ContractCode}' đã tồn tại. Vui lòng nhập mã khác.");

        await ValidateMinimumBaseSalaryAsync(item.BaseSalary, cancellation_token);
        await _dataAccess.InsertAsync(item, cancellation_token);
        return item.ContractCode;
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và hoàn tất cập nhật hợp đồng.
    public async Task<string> UpdateAsync(ContractDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng mã của hồ sơ để xác định bản ghi cần cập nhật.
        ValidateAndNormalize(item);
        if (!await _dataAccess.ExistsAsync(item.ContractCode, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy hợp đồng '{item.ContractCode}' để cập nhật.");

        await ValidateMinimumBaseSalaryAsync(item.BaseSalary, cancellation_token);
        await _dataAccess.UpdateAsync(item, cancellation_token);
        return item.ContractCode;
    }

    // TƯ DUY: Nhận dữ liệu hợp đồng, trả về kết quả lưu hoặc báo lỗi.
    public Task<string> SaveAsync(ContractDto item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
    {
        // Bước 1: Kiểm tra dữ liệu hoặc chuẩn bị tham số trước khi ghi.
        return is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);
    }

    // TƯ DUY: Nhận hoặc lấy mã đã chọn để xóa hợp đồng.
    public Task DeleteAsync(string contract_code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Xác định bản ghi được yêu cầu trước khi gọi thao tác xóa.
        if (string.IsNullOrWhiteSpace(contract_code))
            throw new ArgumentException("Vui lòng chọn mã hợp đồng cần xóa.");
        return _dataAccess.DeleteAsync(contract_code.Trim(), cancellation_token);
    }

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các hợp đồng phù hợp.
    public ArrayList Search(ArrayList source, string? term)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? obj in source)
        {
            if (obj is not ContractDto item)
                continue;

            if (keyword.Length == 0
                || item.ContractCode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.EmployeeCode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.EmployeeName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.ContractType.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }

    /// <summary>Lọc hợp đồng theo nhân viên đang chọn trên màn hình Main–Sub từ danh sách ArrayList.</summary>
    // TƯ DUY: Nhận danh sách và điều kiện, trả về các hợp đồng phù hợp.
    public ArrayList SearchByEmployee(ArrayList source, int employee_id, string? employee_code, string? term = null)
    {
        // Bước 1: Duyệt dữ liệu nguồn và giữ những dòng đáp ứng điều kiện.
        var result = new ArrayList();
        string normalized_code = employee_code?.Trim() ?? string.Empty;
        if (employee_id <= 0 && normalized_code.Length == 0)
            return result;

        string keyword = term?.Trim() ?? string.Empty;
        foreach (object? obj in source)
        {
            if (obj is not ContractDto item)
                continue;

            if (MatchesEmployeeContract(item, employee_id, normalized_code, keyword))
            {
                result.Add(item);
            }
        }

        return result;
    }

    // TƯ DUY: Nhận mức lương và yêu cầu hủy, báo lỗi nếu thấp hơn mức thiết lập.
    private async Task ValidateMinimumBaseSalaryAsync(decimal base_salary, CancellationToken cancellation_token)
    {
        // Bước 1: Chỉ đọc tham số lương tối thiểu khi có cấu hình và lương lớn hơn 0.
        if (_systemParameterDao is null || base_salary <= 0)
            return;

        SystemParameterDto? min_salary_param = await _systemParameterDao.GetByCodeAsync("MIN_BASE_SALARY", cancellation_token);
        if (min_salary_param is null)
            return;

        if (decimal.TryParse(min_salary_param.Value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal min_salary)
            && base_salary < min_salary)
        {
            throw new ArgumentException(
                $"Lương cơ bản hợp đồng ({base_salary:N0}) không được thấp hơn mức lương cơ bản tối thiểu ({min_salary:N0}).");
        }
    }

    // TƯ DUY: Nhận hồ sơ hợp đồng, chuẩn hóa và báo lỗi nếu vi phạm quy tắc.
    private static void ValidateAndNormalize(ContractDto item)
    {
        // Bước 1: Chuẩn hóa các trường trước khi kiểm tra các giới hạn.
        ArgumentNullException.ThrowIfNull(item);
        item.ContractCode = item.ContractCode?.Trim() ?? string.Empty;
        item.EmployeeCode = item.EmployeeCode?.Trim() ?? string.Empty;
        item.ContractType = string.IsNullOrWhiteSpace(item.ContractType) ? "Xác định thời hạn" : item.ContractType.Trim();
        item.Status = string.IsNullOrWhiteSpace(item.Status) ? "Còn hiệu lực" : item.Status.Trim();

        if (string.IsNullOrWhiteSpace(item.ContractCode) || item.ContractCode.Length > 30)
            throw new ArgumentException("Mã hợp đồng bắt buộc và tối đa 30 ký tự.");
        if (item.EmployeeId <= 0 && string.IsNullOrWhiteSpace(item.EmployeeCode))
            throw new ArgumentException("Vui lòng chọn nhân viên cho hợp đồng.");
        if (item.ContractType.Length > 100)
            throw new ArgumentException("Loại hợp đồng tối đa 100 ký tự.");
        if (item.BaseSalary < 0 || item.BaseSalary != decimal.Round(item.BaseSalary, 2))
            throw new ArgumentException("Lương cơ bản phải >= 0 và tối đa 2 chữ số thập phân.");
        if (item.EndDate.HasValue && item.EndDate.Value.Date < item.StartDate.Date)
            throw new ArgumentException("Ngày kết thúc hợp đồng không được nhỏ hơn ngày bắt đầu.");
        if (item.Status.Length > 50)
            throw new ArgumentException("Trạng thái hợp đồng tối đa 50 ký tự.");
    }

    // TƯ DUY: Nhận hồ sơ, mã nhân viên và từ khóa, trả về true nếu hợp đồng khớp.
    private static bool MatchesEmployeeContract(ContractDto item, int employee_id, string normalized_code, string keyword)
    {
        // Bước 1: Xác định đúng nhân viên trước khi kiểm tra nội dung hợp đồng.
        bool matches_employee = (employee_id > 0 && item.EmployeeId == employee_id)
            || (normalized_code.Length > 0 && string.Equals(item.EmployeeCode, normalized_code, StringComparison.OrdinalIgnoreCase));

        if (!matches_employee)
        {
            return false;
        }

        return keyword.Length == 0
            || item.ContractCode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.ContractType.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }
}
