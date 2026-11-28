using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DAO.HumanResources.Employees;
using DAO.Settings;
using DTO.HumanResources.Employees;
using DTO.Settings;

namespace BUS.HumanResources.Employees;

// Kiểm tra hồ sơ và tìm kiếm nhân viên cho EmployeeForm.cs, EmployeeListForm.cs,
// EmployeeExcelService.cs và EmployeesController.cs. EmployeeDao.cs đọc và ghi dữ liệu.
// Tham số hệ thống cung cấp mức lương tối thiểu khi có cấu hình.
public sealed class EmployeeService
{
    private static readonly string[] _searchDateFormats =
    {
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy"
    };

    private readonly EmployeeDao _employeeDao;
    private readonly ISystemParameterDao? _systemParameterDao;

    // TƯ DUY: Nhận DAO nhân viên và DAO tham số tùy chọn để khởi tạo dịch vụ.
    public EmployeeService(EmployeeDao dao, ISystemParameterDao? parameter_dao = null)
    {
        // Bước 1: Lưu hai đối tượng để dùng khi đọc, ghi hoặc kiểm tra hồ sơ.
        _employeeDao = dao;
        _systemParameterDao = parameter_dao;
    }

    // TƯ DUY: Nhận yêu cầu hủy và trả về tác vụ đọc danh sách hồ sơ nhân viên.
    public Task<List<EmployeeDto>> GetAllAsync(CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuyển yêu cầu đọc cho DAO nhân viên.
        return _employeeDao.GetAllAsync(cancellation_token);
    }

    // TƯ DUY: Nhận hồ sơ mới và yêu cầu hủy, trả về mã nhân viên sau khi lưu.
    public async Task<string> AddAsync(EmployeeDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn hóa và kiểm tra hồ sơ trước khi hỏi cơ sở dữ liệu.
        ValidateAndNormalize(item);

        // Bước 2: Báo lỗi nếu đã có nhân viên dùng mã này.
        if (await _employeeDao.ExistsAsync(item.EmployeeCode, cancellation_token))
        {
            throw new InvalidOperationException($"Mã nhân viên '{item.EmployeeCode}' đã tồn tại. Vui lòng nhập mã khác.");
        }

        // Bước 3: Kiểm tra mức lương tối thiểu rồi lưu và trả về mã đã chuẩn hóa.
        await ValidateMinimumBaseSalaryAsync(item.CurrentBaseSalary, cancellation_token);
        await _employeeDao.InsertAsync(item, cancellation_token);
        return item.EmployeeCode;
    }

    // TƯ DUY: Nhận hồ sơ cần sửa và yêu cầu hủy, trả về mã nhân viên sau khi lưu.
    public async Task<string> UpdateAsync(EmployeeDto item, CancellationToken cancellation_token = default)
    {
        // Bước 1: Chuẩn hóa và kiểm tra hồ sơ trước khi hỏi cơ sở dữ liệu.
        ValidateAndNormalize(item);

        // Bước 2: Xác nhận mã thuộc một hồ sơ đang tồn tại.
        if (!await _employeeDao.ExistsAsync(item.EmployeeCode, cancellation_token))
        {
            throw new InvalidOperationException($"Không tìm thấy hồ sơ nhân viên '{item.EmployeeCode}' để cập nhật.");
        }

        // Bước 3: Kiểm tra mức lương tối thiểu rồi cập nhật và trả về mã đã chuẩn hóa.
        await ValidateMinimumBaseSalaryAsync(item.CurrentBaseSalary, cancellation_token);
        await _employeeDao.UpdateAsync(item, cancellation_token);
        return item.EmployeeCode;
    }

    // TƯ DUY: Nhận hồ sơ, chế độ thêm hoặc sửa và yêu cầu hủy, trả về tác vụ lưu hồ sơ.
    public Task<string> SaveAsync(EmployeeDto item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
    {
        // Bước 1: Dùng chức năng sửa khi màn hình đang ở chế độ chỉnh sửa.
        if (is_edit_mode)
        {
            return UpdateAsync(item, cancellation_token);
        }

        // Bước 2: Chế độ mặc định là thêm một hồ sơ mới.
        return AddAsync(item, cancellation_token);
    }

    // TƯ DUY: Nhận mã nhân viên và yêu cầu hủy, trả về tác vụ xóa hồ sơ theo mã.
    public Task DeleteAsync(string employee_code, CancellationToken cancellation_token = default)
    {
        // Bước 1: Yêu cầu mã để xác định hồ sơ cần xóa.
        if (string.IsNullOrWhiteSpace(employee_code))
        {
            throw new ArgumentException("Vui lòng chọn mã nhân viên cần xóa.");
        }

        // Bước 2: Bỏ khoảng trắng hai đầu trước khi chuyển mã cho DAO.
        return _employeeDao.DeleteAsync(employee_code.Trim(), cancellation_token);
    }

    // TƯ DUY: Nhận danh sách và từ khóa, trả về các hồ sơ khớp tìm nhanh.
    public ArrayList Search(ArrayList source, string? term)
    {
        // Bước 1: Chuẩn hóa từ khóa và dùng danh sách mới để giữ nguyên nguồn.
        string keyword = term?.Trim() ?? string.Empty;
        ArrayList matches = new ArrayList();

        // Bước 2: Chỉ xét hồ sơ nhân viên và giữ thứ tự của danh sách nguồn.
        foreach (object? entry in source)
        {
            EmployeeDto? employee = entry as EmployeeDto;
            if (employee != null && MatchesKeyword(employee, keyword))
            {
                matches.Add(employee);
            }
        }

        return matches;
    }

    // TƯ DUY: Nhận một hồ sơ và từ khóa đã chuẩn hóa, trả về true nếu hồ sơ khớp.
    private static bool MatchesKeyword(EmployeeDto employee, string keyword)
    {
        // Bước 1: Từ khóa rỗng khớp mọi hồ sơ, còn từ khóa có nội dung chỉ cần khớp một trường.
        return keyword.Length == 0
            || employee.EmployeeCode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || employee.FullName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || employee.DepartmentCode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || employee.DepartmentName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || employee.PositionName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || employee.PhoneNumber.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    // TƯ DUY: Nhận danh sách và các điều kiện, trả về hồ sơ khớp sau khi ghép các điều kiện.
    public ArrayList SearchAdvanced(ArrayList source, IReadOnlyList<EmployeeSearchCondition> conditions)
    {
        // Bước 1: Trả về bản sao danh sách nguồn khi người dùng chưa đặt điều kiện.
        ArgumentNullException.ThrowIfNull(source);
        if (conditions == null || conditions.Count == 0)
        {
            return new ArrayList(source);
        }

        // Bước 2: Kiểm tra và chuyển kiểu mọi điều kiện, kể cả khi danh sách nguồn rỗng.
        List<PreparedSearchCondition> preparedConditions = PrepareSearchConditions(conditions);

        // Bước 3: Ghép các điều kiện cho từng hồ sơ và giữ thứ tự của danh sách nguồn.
        ArrayList matches = new ArrayList();
        foreach (object? entry in source)
        {
            EmployeeDto? employee = entry as EmployeeDto;
            if (employee != null && MatchesSearchConditions(employee, preparedConditions))
            {
                matches.Add(employee);
            }
        }

        return matches;
    }

    // TƯ DUY: Nhận các điều kiện người dùng nhập và trả về các điều kiện đã kiểm tra.
    private static List<PreparedSearchCondition> PrepareSearchConditions(IReadOnlyList<EmployeeSearchCondition> conditions)
    {
        // Bước 1: Chuẩn hóa từng điều kiện theo thứ tự người dùng nhập.
        List<PreparedSearchCondition> preparedConditions = new List<PreparedSearchCondition>(conditions.Count);
        foreach (EmployeeSearchCondition condition in conditions)
        {
            PreparedSearchCondition preparedCondition = new PreparedSearchCondition
            {
                LogicalOperator = (condition.LogicalOperator?.Trim() ?? "AND").ToUpperInvariant()
            };

            // Bước 2: Kiểm tra cách ghép trước khi đọc trường, toán tử và giá trị.
            if (preparedCondition.LogicalOperator != "AND"
                && preparedCondition.LogicalOperator != "OR"
                && preparedCondition.LogicalOperator != "NOT")
            {
                throw new ArgumentException($"Phép kết hợp '{condition.LogicalOperator}' không hợp lệ (chỉ dùng AND, OR hoặc NOT).");
            }

            // Bước 3: Chuẩn bị giá trị đúng kiểu để dùng lại cho mọi hồ sơ.
            PrepareComparison(condition, preparedCondition);
            preparedConditions.Add(preparedCondition);
        }

        return preparedConditions;
    }

    // TƯ DUY: Nhận điều kiện nhập và điền trường, toán tử, giá trị đã kiểm tra vào điều kiện lọc.
    private static void PrepareComparison(EmployeeSearchCondition condition, PreparedSearchCondition preparedCondition)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu rồi chuẩn hóa chữ hoa cho toán tử.
        string fieldName = condition.FieldName?.Trim() ?? string.Empty;
        string comparisonOperator = (condition.ComparisonOperator?.Trim() ?? "=").ToUpperInvariant();
        string searchValue = condition.Value?.Trim() ?? string.Empty;
        preparedCondition.FieldName = fieldName;
        preparedCondition.ComparisonOperator = comparisonOperator;

        // Bước 2: Kiểm tra toán tử và đọc giá trị theo kiểu của trường.
        if (IsDateField(fieldName))
        {
            preparedCondition.DateValue = ParseSearchDate(fieldName, comparisonOperator, searchValue);
        }
        else if (fieldName == nameof(EmployeeDto.CurrentBaseSalary))
        {
            preparedCondition.SalaryValue = ParseSearchSalary(fieldName, comparisonOperator, searchValue);
        }
        else
        {
            ValidateTextComparison(fieldName, comparisonOperator);
            preparedCondition.TextValue = searchValue;
        }
    }

    // TƯ DUY: Nhận một hồ sơ và các điều kiện đã kiểm tra, trả về kết quả ghép từ trái sang phải.
    private static bool MatchesSearchConditions(EmployeeDto employee, List<PreparedSearchCondition> conditions)
    {
        // Bước 1: Lấy kết quả từng phép so sánh trước khi ghép với kết quả trước đó.
        bool combinedMatch = false;
        for (int conditionIndex = 0; conditionIndex < conditions.Count; conditionIndex++)
        {
            PreparedSearchCondition condition = conditions[conditionIndex];
            bool conditionMatches = MatchesCondition(employee, condition);

            // Bước 2: Điều kiện đầu xác lập kết quả, còn NOT đảo kết quả của điều kiện này.
            if (conditionIndex == 0)
            {
                combinedMatch = conditionMatches;
                if (condition.LogicalOperator == "NOT")
                {
                    combinedMatch = !conditionMatches;
                }

                continue;
            }

            // Bước 3: Từ điều kiện thứ hai, ghép với kết quả đã tích lũy.
            combinedMatch = CombineMatches(combinedMatch, conditionMatches, condition.LogicalOperator);
        }

        return combinedMatch;
    }

    // TƯ DUY: Nhận hai kết quả và toán tử logic, trả về kết quả sau khi ghép.
    private static bool CombineMatches(bool previousMatch, bool currentMatch, string logicalOperator)
    {
        // Bước 1: AND cần cả hai kết quả, còn OR chỉ cần một kết quả khớp.
        if (logicalOperator == "AND")
        {
            return previousMatch && currentMatch;
        }

        if (logicalOperator == "OR")
        {
            return previousMatch || currentMatch;
        }

        // Bước 2: NOT giữ hồ sơ đã khớp nếu điều kiện hiện tại sai.
        return previousMatch && !currentMatch;
    }

    // TƯ DUY: Nhận hồ sơ và một điều kiện đã kiểm tra, trả về true nếu phép so sánh đúng.
    private static bool MatchesCondition(EmployeeDto employee, PreparedSearchCondition condition)
    {
        // Bước 1: Với trường ngày, chỉ so sánh ngày và bỏ phần giờ.
        if (IsDateField(condition.FieldName))
        {
            DateTime employeeDate = employee.HireDate.Date;
            if (condition.FieldName == nameof(EmployeeDto.DateOfBirth))
            {
                employeeDate = employee.DateOfBirth.Date;
            }

            int comparisonResult = employeeDate.CompareTo(condition.DateValue.Date);
            return MatchesOrderedComparison(comparisonResult, condition.ComparisonOperator);
        }

        // Bước 2: Với lương, so sánh hai giá trị số thập phân.
        if (condition.FieldName == nameof(EmployeeDto.CurrentBaseSalary))
        {
            int comparisonResult = employee.CurrentBaseSalary.CompareTo(condition.SalaryValue);
            return MatchesOrderedComparison(comparisonResult, condition.ComparisonOperator);
        }

        // Bước 3: Đọc giá trị của trường văn bản rồi áp dụng toán tử chuỗi.
        string employeeValue = ReadSearchText(employee, condition.FieldName);
        return MatchesTextComparison(employeeValue, condition.ComparisonOperator, condition.TextValue);
    }

    // TƯ DUY: Nhận tên trường và trả về true nếu đó là trường lưu ngày.
    private static bool IsDateField(string fieldName)
    {
        // Bước 1: Hai trường ngày dùng cùng quy tắc định dạng và so sánh.
        return fieldName == nameof(EmployeeDto.HireDate) || fieldName == nameof(EmployeeDto.DateOfBirth);
    }

    // TƯ DUY: Nhận tên trường và toán tử chuỗi, báo lỗi nếu một trong hai không được hỗ trợ.
    private static void ValidateTextComparison(string fieldName, string comparisonOperator)
    {
        // Bước 1: Kiểm tra tên trường trước để báo đúng lỗi ngay cả khi toán tử cũng sai.
        switch (fieldName)
        {
            case nameof(EmployeeDto.EmployeeCode):
            case nameof(EmployeeDto.LastName):
            case nameof(EmployeeDto.FirstName):
            case nameof(EmployeeDto.FullName):
            case nameof(EmployeeDto.Gender):
            case nameof(EmployeeDto.PhoneNumber):
            case nameof(EmployeeDto.Email):
            case nameof(EmployeeDto.DepartmentCode):
            case nameof(EmployeeDto.DepartmentName):
            case nameof(EmployeeDto.PositionCode):
            case nameof(EmployeeDto.PositionName):
            case nameof(EmployeeDto.Status):
            case nameof(EmployeeDto.Degree):
                break;
            default:
                throw new ArgumentException($"Trường tìm kiếm '{fieldName}' không tồn tại trong hồ sơ nhân viên.");
        }

        // Bước 2: Trường văn bản chỉ hỗ trợ bằng, khác hoặc chứa từ khóa.
        if (comparisonOperator != "=" && comparisonOperator != "<>" && comparisonOperator != "LIKE")
        {
            throw new ArgumentException($"Trường kiểu chuỗi '{fieldName}' chỉ hỗ trợ toán tử '=', '<>' hoặc 'LIKE'.");
        }
    }

    // TƯ DUY: Nhận hồ sơ và tên trường đã kiểm tra, trả về nội dung văn bản của trường.
    private static string ReadSearchText(EmployeeDto employee, string fieldName)
    {
        // Bước 1: Đọc đúng thuộc tính và dùng chuỗi rỗng cho email, bằng cấp chưa có.
        switch (fieldName)
        {
            case nameof(EmployeeDto.EmployeeCode): return employee.EmployeeCode;
            case nameof(EmployeeDto.LastName): return employee.LastName;
            case nameof(EmployeeDto.FirstName): return employee.FirstName;
            case nameof(EmployeeDto.FullName): return employee.FullName;
            case nameof(EmployeeDto.Gender): return employee.Gender;
            case nameof(EmployeeDto.PhoneNumber): return employee.PhoneNumber;
            case nameof(EmployeeDto.Email): return employee.Email ?? string.Empty;
            case nameof(EmployeeDto.DepartmentCode): return employee.DepartmentCode;
            case nameof(EmployeeDto.DepartmentName): return employee.DepartmentName;
            case nameof(EmployeeDto.PositionCode): return employee.PositionCode;
            case nameof(EmployeeDto.PositionName): return employee.PositionName;
            case nameof(EmployeeDto.Status): return employee.Status;
            case nameof(EmployeeDto.Degree): return employee.Degree ?? string.Empty;
            default:
                throw new ArgumentException($"Trường tìm kiếm '{fieldName}' không tồn tại trong hồ sơ nhân viên.");
        }
    }

    // TƯ DUY: Nhận hai chuỗi và toán tử, trả về kết quả so sánh bỏ qua phân biệt hoa thường.
    private static bool MatchesTextComparison(string employeeValue, string comparisonOperator, string searchValue)
    {
        // Bước 1: Xử lý bằng và khác bằng cách so sánh toàn bộ chuỗi.
        if (comparisonOperator == "=")
        {
            return string.Equals(employeeValue, searchValue, StringComparison.OrdinalIgnoreCase);
        }

        if (comparisonOperator == "<>")
        {
            return !string.Equals(employeeValue, searchValue, StringComparison.OrdinalIgnoreCase);
        }

        // Bước 2: Với LIKE, kiểm tra từ khóa có nằm trong nội dung hay không.
        return employeeValue.Contains(searchValue, StringComparison.OrdinalIgnoreCase);
    }

    // TƯ DUY: Nhận trường ngày, toán tử và chuỗi nhập, trả về ngày đã kiểm tra.
    private static DateTime ParseSearchDate(string fieldName, string comparisonOperator, string searchValue)
    {
        // Bước 1: Kiểm tra toán tử trước khi đọc giá trị để giữ đúng thứ tự báo lỗi.
        if (!IsOrderedOperator(comparisonOperator))
        {
            throw new ArgumentException($"Trường ngày '{fieldName}' chỉ hỗ trợ toán tử '=', '<>', '>', '>=', '<', '<='.");
        }

        // Bước 2: Chỉ chấp nhận các định dạng ngày mà màn hình đang hỗ trợ.
        if (!DateTime.TryParseExact(searchValue, _searchDateFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out DateTime targetDate))
        {
            throw new ArgumentException($"Giá trị '{searchValue}' cho trường '{fieldName}' không đúng định dạng ngày (ví dụ: 15/01/2025 hoặc 2025-01-15).");
        }

        return targetDate;
    }

    // TƯ DUY: Nhận trường lương, toán tử và chuỗi nhập, trả về số lương đã kiểm tra.
    private static decimal ParseSearchSalary(string fieldName, string comparisonOperator, string searchValue)
    {
        // Bước 1: Kiểm tra toán tử trước khi đọc giá trị lương.
        if (!IsOrderedOperator(comparisonOperator))
        {
            throw new ArgumentException($"Trường số '{fieldName}' chỉ hỗ trợ toán tử '=', '<>', '>', '>=', '<', '<='.");
        }

        // Bước 2: Thử định dạng chuẩn trước, rồi thử định dạng số trên máy người dùng.
        if (decimal.TryParse(searchValue, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal targetSalary)
            || decimal.TryParse(searchValue, NumberStyles.Number, CultureInfo.CurrentCulture, out targetSalary))
        {
            return targetSalary;
        }

        // Bước 3: Nếu vẫn thất bại, bỏ dấu phẩy và dấu chấm rồi thử cách đọc cũ lần cuối.
        string digitsWithSeparatorsRemoved = searchValue.Replace(",", string.Empty).Replace(".", string.Empty);
        if (decimal.TryParse(digitsWithSeparatorsRemoved, NumberStyles.Number, CultureInfo.InvariantCulture, out targetSalary))
        {
            return targetSalary;
        }

        throw new ArgumentException($"Giá trị '{searchValue}' cho trường '{fieldName}' phải là số hợp lệ.");
    }

    // TƯ DUY: Nhận toán tử và trả về true nếu toán tử được hỗ trợ cho ngày và lương.
    private static bool IsOrderedOperator(string comparisonOperator)
    {
        // Bước 1: Ngày và lương dùng chung sáu phép so sánh thứ tự.
        return comparisonOperator == "=" || comparisonOperator == "<>"
            || comparisonOperator == ">" || comparisonOperator == ">="
            || comparisonOperator == "<" || comparisonOperator == "<=";
    }

    // TƯ DUY: Nhận kết quả CompareTo và toán tử, trả về true nếu thỏa điều kiện.
    private static bool MatchesOrderedComparison(int comparisonResult, string comparisonOperator)
    {
        // Bước 1: Số âm nghĩa là nhỏ hơn, số dương là lớn hơn, còn 0 là bằng nhau.
        switch (comparisonOperator)
        {
            case "=": return comparisonResult == 0;
            case "<>": return comparisonResult != 0;
            case ">": return comparisonResult > 0;
            case ">=": return comparisonResult >= 0;
            case "<": return comparisonResult < 0;
            case "<=": return comparisonResult <= 0;
            default: return false;
        }
    }

    // TƯ DUY: Nhận mức lương và yêu cầu hủy, báo lỗi nếu lương dương thấp hơn mức cấu hình.
    private async Task ValidateMinimumBaseSalaryAsync(decimal currentBaseSalary, CancellationToken cancellationToken)
    {
        // Bước 1: Chỉ tra tham số khi có DAO tham số và mức lương lớn hơn 0.
        if (_systemParameterDao == null || currentBaseSalary <= 0)
        {
            return;
        }

        // Bước 2: Đọc cấu hình mức lương tối thiểu nếu hệ thống có khai báo.
        SystemParameterDto? minimumSalaryParameter = await _systemParameterDao.GetByCodeAsync("MIN_BASE_SALARY", cancellationToken);
        if (minimumSalaryParameter == null)
        {
            return;
        }

        // Bước 3: Chỉ áp dụng giới hạn khi đọc được giá trị số từ cấu hình.
        if (decimal.TryParse(minimumSalaryParameter.Value.Trim(), NumberStyles.Number,
                CultureInfo.InvariantCulture, out decimal minimumSalary)
            && currentBaseSalary < minimumSalary)
        {
            throw new ArgumentException(
                $"Lương cơ bản hiện hành ({currentBaseSalary:N0}) không được nhỏ hơn mức lương cơ bản tối thiểu theo tham số hệ thống ({minimumSalary:N0}).");
        }
    }

    // TƯ DUY: Nhận hồ sơ, chuẩn hóa trực tiếp và báo lỗi nếu dữ liệu chưa hợp lệ.
    private static void ValidateAndNormalize(EmployeeDto item)
    {
        // Bước 1: Chuẩn hóa toàn bộ hồ sơ trước khi xét bất kỳ lỗi dữ liệu nào.
        ArgumentNullException.ThrowIfNull(item);
        NormalizeEmployeeData(item);

        // Bước 2: Kiểm tra theo thứ tự để luôn báo cùng lỗi đầu tiên khi có nhiều lỗi.
        ValidateEmployeeIdentity(item);
        ValidateEmployeeDates(item);
        ValidateEmployeeContact(item);
        ValidateSalaryAndDegree(item);
    }

    // TƯ DUY: Nhận hồ sơ và chuẩn hóa mã, họ tên, liên hệ và trạng thái ngay trên hồ sơ.
    private static void NormalizeEmployeeData(EmployeeDto employee)
    {
        // Bước 1: Bỏ khoảng trắng hai đầu và đồng bộ các trường họ tên.
        employee.EmployeeCode = employee.EmployeeCode?.Trim() ?? string.Empty;
        employee.SynchronizeNameFields();
        employee.Gender = string.IsNullOrWhiteSpace(employee.Gender) ? "Nam" : employee.Gender.Trim();
        employee.PhoneNumber = employee.PhoneNumber?.Trim() ?? string.Empty;
        employee.Email = string.IsNullOrWhiteSpace(employee.Email) ? null : employee.Email.Trim();
        employee.DepartmentCode = employee.DepartmentCode?.Trim() ?? string.Empty;
        employee.PositionCode = employee.PositionCode?.Trim() ?? string.Empty;

        // Bước 2: Đồng bộ trạng thái và lưu bằng cấp rỗng dưới dạng null.
        NormalizeEmploymentStatus(employee);
        employee.Degree = string.IsNullOrWhiteSpace(employee.Degree) ? null : employee.Degree.Trim();
    }

    // TƯ DUY: Nhận hồ sơ và cập nhật trạng thái làm việc cùng cờ IsActive ngay trên hồ sơ.
    private static void NormalizeEmploymentStatus(EmployeeDto employee)
    {
        // Bước 1: Khi trạng thái để trống, dùng IsActive để chọn trạng thái mặc định.
        if (string.IsNullOrWhiteSpace(employee.Status))
        {
            if (employee.IsActive)
            {
                employee.Status = "Đang làm việc";
            }
            else
            {
                employee.Status = "Đã nghỉ việc";
            }
        }
        else
        {
            employee.Status = employee.Status.Trim();
        }

        // Bước 2: Đồng bộ cờ hoạt động theo trạng thái đã chuẩn hóa.
        employee.IsActive = !employee.Status.Equals("Đã nghỉ việc", StringComparison.OrdinalIgnoreCase);
    }

    // TƯ DUY: Nhận hồ sơ đã chuẩn hóa và báo lỗi nếu mã hoặc họ tên vượt quy định.
    private static void ValidateEmployeeIdentity(EmployeeDto employee)
    {
        // Bước 1: Mã và họ tên đầy đủ là bắt buộc và có giới hạn độ dài riêng.
        if (string.IsNullOrWhiteSpace(employee.EmployeeCode) || employee.EmployeeCode.Length > 20)
        {
            throw new ArgumentException("Mã nhân viên bắt buộc và tối đa 20 ký tự.");
        }

        if (string.IsNullOrWhiteSpace(employee.FullName) || employee.FullName.Length > 150)
        {
            throw new ArgumentException("Họ và tên nhân viên bắt buộc và tối đa 150 ký tự.");
        }

        // Bước 2: Kiểm tra giới hạn của từng phần họ và tên.
        if (employee.LastName.Length > 100 || employee.FirstName.Length > 50)
        {
            throw new ArgumentException("Họ tối đa 100 ký tự, Tên tối đa 50 ký tự.");
        }
    }

    // TƯ DUY: Nhận hồ sơ đã chuẩn hóa và báo lỗi nếu ngày sinh hoặc ngày vào làm không hợp lệ.
    private static void ValidateEmployeeDates(EmployeeDto employee)
    {
        // Bước 1: Yêu cầu ngày sinh và bảo đảm nhân viên đã đủ 15 tuổi.
        if (employee.DateOfBirth == default || employee.DateOfBirth.Date > DateTime.Today.AddYears(-15))
        {
            throw new ArgumentException("Ngày sinh không hợp lệ (nhân viên phải từ 15 tuổi trở lên).");
        }

        // Bước 2: Yêu cầu ngày vào làm hợp lệ và xét ngày này sau khi đã kiểm tra ngày sinh.
        if (employee.HireDate == default)
        {
            throw new ArgumentException("Ngày vào làm không hợp lệ.");
        }

        if (employee.HireDate.Date < employee.DateOfBirth.Date)
        {
            throw new ArgumentException("Ngày vào làm không được nhỏ hơn ngày sinh.");
        }
    }

    // TƯ DUY: Nhận hồ sơ đã chuẩn hóa và báo lỗi nếu số điện thoại hoặc email không hợp lệ.
    private static void ValidateEmployeeContact(EmployeeDto employee)
    {
        // Bước 1: Giới hạn số ký tự của số điện thoại.
        if (employee.PhoneNumber.Length > 20)
        {
            throw new ArgumentException("Số điện thoại tối đa 20 ký tự.");
        }

        // Bước 2: Chỉ kiểm tra độ dài và ký tự @ khi nhân viên có email.
        if (employee.Email != null && (employee.Email.Length > 254 || !employee.Email.Contains('@')))
        {
            throw new ArgumentException("Địa chỉ email không hợp lệ.");
        }
    }

    // TƯ DUY: Nhận hồ sơ đã chuẩn hóa và báo lỗi nếu lương hoặc bằng cấp vượt quy định.
    private static void ValidateSalaryAndDegree(EmployeeDto employee)
    {
        // Bước 1: Lương phải không âm và có tối đa hai chữ số thập phân.
        if (employee.CurrentBaseSalary < 0 || employee.CurrentBaseSalary != decimal.Round(employee.CurrentBaseSalary, 2))
        {
            throw new ArgumentException("Lương cơ bản hiện hành phải >= 0 và tối đa 2 chữ số thập phân.");
        }

        // Bước 2: Chỉ kiểm tra độ dài khi người dùng có nhập bằng cấp.
        if (employee.Degree != null && employee.Degree.Length > 100)
        {
            throw new ArgumentException("Bằng cấp tối đa 100 ký tự.");
        }
    }

    // Lưu điều kiện đã kiểm tra để dùng lại khi so sánh từng hồ sơ trong SearchAdvanced.
    private sealed class PreparedSearchCondition
    {
        public string LogicalOperator { get; set; } = string.Empty;
        public string FieldName { get; set; } = string.Empty;
        public string ComparisonOperator { get; set; } = string.Empty;
        public string TextValue { get; set; } = string.Empty;
        public DateTime DateValue { get; set; }
        public decimal SalaryValue { get; set; }
    }
}
