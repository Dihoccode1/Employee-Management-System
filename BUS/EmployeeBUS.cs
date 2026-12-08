using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using DAO;

namespace BUS;

/// <summary>Nghiệp vụ Nhân viên: tách thêm/sửa, kiểm tra tham số lương tối thiểu, tìm kiếm cơ bản & nâng cao trên ArrayList.</summary>
public sealed class EmployeeBUS(EmployeeDAO dao, ISystemParameterDAO? parameter_dao = null)
{
    private static readonly string[] _date_formats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy"
    ];

    public Task<List<Employee>> GetAllAsync(CancellationToken cancellation_token = default)
        => dao.GetAllAsync(cancellation_token);

    public Task<string> GetNextIdPreviewAsync(CancellationToken cancellation_token = default)
        => dao.GetNextIdPreviewAsync(cancellation_token);

    // Gán nhân viên có sẵn; chỉ thay khóa ngoại, không lưu lại toàn bộ hồ sơ.
    public Task AssignDepartmentAsync(string employee_id, string department_id, CancellationToken cancellation_token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employee_id);
        ArgumentException.ThrowIfNullOrWhiteSpace(department_id);
        return dao.AssignDepartmentAsync(employee_id.Trim(), department_id.Trim(), cancellation_token);
    }

    public Task AssignPositionAsync(string employee_id, string position_id, CancellationToken cancellation_token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(employee_id);
        ArgumentException.ThrowIfNullOrWhiteSpace(position_id);
        return dao.AssignPositionAsync(employee_id.Trim(), position_id.Trim(), cancellation_token);
    }

    public async Task<string> AddAsync(Employee item, CancellationToken cancellation_token = default)
    {
        ValidateAndNormalize(item);
        CreationPeriodValidation.Day(item.HireDate,"Ngày vào làm");

        await ValidateMinimumBaseSalaryAsync(item.CurrentBaseSalary, cancellation_token);
        await dao.AddAsync(item, cancellation_token);
        return item.Id;
    }

    // Kiểm tra toàn bộ lô trước khi gọi DAO, bao gồm mức lương tối thiểu trong cơ sở dữ liệu.
    public async Task AddBatchAsync(IReadOnlyList<Employee> items, CancellationToken cancellation_token = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        foreach (Employee item in items)
        {
            ValidateAndNormalize(item);
            CreationPeriodValidation.Day(item.HireDate,"Ngày vào làm");
            await ValidateMinimumBaseSalaryAsync(item.CurrentBaseSalary, cancellation_token);
        }
        if (items.Count > 0) await dao.AddBatchAsync(items, cancellation_token);
    }

    public async Task<string> UpdateAsync(Employee item, CancellationToken cancellation_token = default)
    {
        ValidateAndNormalize(item);
        if (!await dao.ExistsAsync(item.Id, cancellation_token))
            throw new InvalidOperationException($"Không tìm thấy hồ sơ nhân viên '{item.Id}' để cập nhật.");

        await ValidateMinimumBaseSalaryAsync(item.CurrentBaseSalary, cancellation_token);
        await dao.UpdateAsync(item, cancellation_token);
        return item.Id;
    }

    public Task<string> SaveAsync(Employee item, bool is_edit_mode = false, CancellationToken cancellation_token = default)
        => is_edit_mode ? UpdateAsync(item, cancellation_token) : AddAsync(item, cancellation_token);

    public Task DeleteAsync(string employee_id, CancellationToken cancellation_token = default)
    {
        if (string.IsNullOrWhiteSpace(employee_id))
            throw new ArgumentException("Vui lòng chọn mã nhân viên cần xóa.");
        return dao.DeleteAsync(employee_id.Trim(), cancellation_token);
    }

    public ArrayList Search(ArrayList source, string? term)
    {
        var result = new ArrayList();
        string keyword = term?.Trim() ?? string.Empty;
        var matches_name = BuildNameMatcher(keyword);
        foreach (object? instance in source)
        {
            if (instance is not Employee item)
                continue;

            if (keyword.Length == 0
                || item.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || matches_name(item.FullName)
                || item.DepartmentName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.PositionName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || item.PhoneNumber.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(item);
            }
        }
        return result;
    }

    // Tìm theo các ô có nhãn trên GUI. Khoảng lương/ngày là một tiêu chí để OR không làm sai khoảng.
    public ArrayList SearchFiltered(ArrayList source, EmployeeSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.SalaryFrom < 0 || filter.SalaryTo < 0)
            throw new ArgumentException("Lương cần tìm phải lớn hơn hoặc bằng 0.");
        if (filter.SalaryFrom > filter.SalaryTo)
            throw new ArgumentException("Lương từ không được lớn hơn Lương đến.");
        if (filter.HiredFrom?.Date > filter.HiredTo?.Date)
            throw new ArgumentException("Ngày vào làm từ không được sau Đến ngày.");

        var criteria = new List<Func<Employee, bool>>();
        string name = filter.Name.Trim();
        string employee_id = filter.EmployeeId.Trim();
        if (name.Length > 0)
        {
            var matches_name = BuildNameMatcher(name);
            criteria.Add(item => matches_name(item.FullName));
        }
        if (employee_id.Length > 0) criteria.Add(item => item.Id.Contains(employee_id, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(filter.DepartmentId)) criteria.Add(item => string.Equals(item.DepartmentId, filter.DepartmentId, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(filter.PositionId)) criteria.Add(item => string.Equals(item.PositionId, filter.PositionId, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(filter.Status)) criteria.Add(item => string.Equals(item.Status, filter.Status, StringComparison.OrdinalIgnoreCase));
        if (filter.SalaryFrom.HasValue || filter.SalaryTo.HasValue)
            criteria.Add(item => (!filter.SalaryFrom.HasValue || item.CurrentBaseSalary >= filter.SalaryFrom.Value)
                && (!filter.SalaryTo.HasValue || item.CurrentBaseSalary <= filter.SalaryTo.Value));
        if (filter.HiredFrom.HasValue || filter.HiredTo.HasValue)
            criteria.Add(item => (!filter.HiredFrom.HasValue || item.HireDate.Date >= filter.HiredFrom.Value.Date)
                && (!filter.HiredTo.HasValue || item.HireDate.Date <= filter.HiredTo.Value.Date));
        if (criteria.Count == 0 && filter.ExcludeMatches)
            throw new ArgumentException("Nhập ít nhất một thông tin trước khi chọn Loại trừ kết quả khớp.");

        var result = new ArrayList();
        foreach (object? instance in source)
        {
            if (instance is not Employee emp) continue;
            bool matched = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(emp)) : criteria.All(test => test(emp)));
            if (filter.ExcludeMatches ? !matched : matched) result.Add(emp);
        }
        return result;
    }

    // Khớp nguyên từ/cụm từ, không để "An" khớp "Anh", "Khang", "Trang" hoặc "Thanh".
    private static Func<string, bool> BuildNameMatcher(string keyword)
    {
        var words = keyword.Normalize().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return _ => true;
        string color = @"(?<![\p{L}\p{M}\p{N}_])" + string.Join(@"\s+", words.Select(Regex.Escape)) + @"(?![\p{L}\p{M}\p{N}_])";
        var matcher = new Regex(color, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return name => matcher.IsMatch(name.Normalize());
    }

    /// <summary>Tìm kiếm nâng cao trên ArrayList với tổ hợp điều kiện AND, OR, NOT và kiểm tra kiểu dữ liệu từng trường.</summary>
    public ArrayList SearchAdvanced(ArrayList source, IReadOnlyList<EmployeeSearchCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (conditions is null || conditions.Count == 0)
            return new ArrayList(source);

        // Kiểm tra định dạng giá trị và toán tử cho toàn bộ điều kiện trước khi lọc.
        var parsed_predicates = new List<(string logic, Func<Employee, bool> matcher)>(conditions.Count);
        foreach (EmployeeSearchCondition condition in conditions)
        {
            string logic = (condition.LogicalOperator?.Trim() ?? "AND").ToUpperInvariant();
            if (logic is not ("AND" or "OR" or "NOT"))
                throw new ArgumentException($"Phép kết hợp '{condition.LogicalOperator}' không hợp lệ (chỉ dùng AND, OR hoặc NOT).");

            Func<Employee, bool> matcher = BuildFieldMatcher(condition);
            parsed_predicates.Add((logic, matcher));
        }

        var result = new ArrayList();
        foreach (object? instance in source)
        {
            if (instance is not Employee emp)
                continue;

            bool combined = false;
            for (int index = 0; index < parsed_predicates.Count; index++)
            {
                (string logic, Func<Employee, bool> matcher) = parsed_predicates[index];
                bool matched = matcher(emp);

                if (index == 0)
                {
                    combined = logic == "NOT" ? !matched : matched;
                    continue;
                }

                combined = logic switch
                {
                    "AND" => combined && matched,
                    "OR" => combined || matched,
                    "NOT" => combined && !matched,
                    _ => combined
                };
            }

            if (combined)
                result.Add(emp);
        }

        return result;
    }

    private async Task ValidateMinimumBaseSalaryAsync(decimal current_base_salary, CancellationToken cancellation_token)
    {
        if (parameter_dao is null || current_base_salary <= 0)
            return;

        SystemParameter? min_salary_param = await parameter_dao.GetByCodeAsync("MIN_BASE_SALARY", cancellation_token);
        if (min_salary_param is null)
            return;

        if (decimal.TryParse(min_salary_param.Value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal min_salary)
            && current_base_salary < min_salary)
        {
            throw new ArgumentException(
                $"Lương cơ bản hiện hành ({current_base_salary:N0}) không được nhỏ hơn mức lương cơ bản tối thiểu theo tham số hệ thống ({min_salary:N0}).");
        }
    }

    private static void ValidateAndNormalize(Employee item)
    {
        ArgumentNullException.ThrowIfNull(item);
        item.SynchronizeFullName();
        item.Gender = string.IsNullOrWhiteSpace(item.Gender) ? "Nam" : item.Gender.Trim();
        item.PhoneNumber = item.PhoneNumber?.Trim() ?? string.Empty;
        item.Email = string.IsNullOrWhiteSpace(item.Email) ? null : item.Email.Trim();
        item.Status = string.IsNullOrWhiteSpace(item.Status)
            ? (item.IsActive ? "Đang làm việc" : "Đã nghỉ việc")
            : item.Status.Trim();
        item.IsActive = !item.Status.Equals("Đã nghỉ việc", StringComparison.OrdinalIgnoreCase);
        item.Degree = string.IsNullOrWhiteSpace(item.Degree) ? null : item.Degree.Trim();

        if (string.IsNullOrWhiteSpace(item.FullName) || item.FullName.Length > 150)
            throw new ArgumentException("Họ và tên nhân viên bắt buộc và tối đa 150 ký tự.");
        if (item.LastName.Length > 100 || item.FirstName.Length > 50)
            throw new ArgumentException("Họ tối đa 100 ký tự, Tên tối đa 50 ký tự.");
        if (item.DateOfBirth == default || item.DateOfBirth.Date > DateTime.Today.AddYears(-15))
            throw new ArgumentException("Ngày sinh không hợp lệ (nhân viên phải từ 15 tuổi trở lên).");
        if (item.HireDate == default)
            throw new ArgumentException("Ngày vào làm không hợp lệ.");
        if (item.HireDate.Date < item.DateOfBirth.Date)
            throw new ArgumentException("Ngày vào làm không được nhỏ hơn ngày sinh.");
        if (item.PhoneNumber.Length > 20)
            throw new ArgumentException("Số điện thoại tối đa 20 ký tự.");
        if (item.Email is not null && (item.Email.Length > 254 || !item.Email.Contains('@')))
            throw new ArgumentException("Địa chỉ email không hợp lệ.");
        if (item.CurrentBaseSalary < 0 || item.CurrentBaseSalary != decimal.Round(item.CurrentBaseSalary, 2))
            throw new ArgumentException("Lương cơ bản hiện hành phải >= 0 và tối đa 2 chữ số thập phân.");
        if (item.Degree is not null && item.Degree.Length > 100)
            throw new ArgumentException("Bằng cấp tối đa 100 ký tự.");
    }

    private static Func<Employee, bool> BuildFieldMatcher(EmployeeSearchCondition condition)
    {
        string field = condition.FieldName?.Trim() ?? string.Empty;
        string op = (condition.ComparisonOperator?.Trim() ?? "=").ToUpperInvariant();
        string raw_value = condition.Value?.Trim() ?? string.Empty;

        return field switch
        {
            nameof(Employee.HireDate) or nameof(Employee.DateOfBirth) => BuildDateMatcher(field, op, raw_value),
            nameof(Employee.CurrentBaseSalary) => BuildDecimalMatcher(field, op, raw_value),
            nameof(Employee.Id) => BuildStringMatcher(e => e.Id, field, op, raw_value),
            nameof(Employee.LastName) => BuildStringMatcher(e => e.LastName, field, op, raw_value),
            nameof(Employee.FirstName) => BuildStringMatcher(e => e.FirstName, field, op, raw_value),
            nameof(Employee.FullName) => BuildStringMatcher(e => e.FullName, field, op, raw_value),
            nameof(Employee.Gender) => BuildStringMatcher(e => e.Gender, field, op, raw_value),
            nameof(Employee.PhoneNumber) => BuildStringMatcher(e => e.PhoneNumber, field, op, raw_value),
            nameof(Employee.Email) => BuildStringMatcher(e => e.Email ?? string.Empty, field, op, raw_value),
            nameof(Employee.DepartmentName) => BuildStringMatcher(e => e.DepartmentName, field, op, raw_value),
            nameof(Employee.PositionName) => BuildStringMatcher(e => e.PositionName, field, op, raw_value),
            nameof(Employee.Status) => BuildStringMatcher(e => e.Status, field, op, raw_value),
            nameof(Employee.Degree) => BuildStringMatcher(e => e.Degree ?? string.Empty, field, op, raw_value),
            _ => throw new ArgumentException($"Trường tìm kiếm '{field}' không tồn tại trong hồ sơ nhân viên.")
        };
    }

    private static Func<Employee, bool> BuildStringMatcher(Func<Employee, string> selector, string field, string op, string value)
    {
        if (op is not ("=" or "<>" or "LIKE"))
            throw new ArgumentException($"Trường kiểu chuỗi '{field}' chỉ hỗ trợ toán tử '=', '<>' hoặc 'LIKE'.");

        return op switch
        {
            "=" => e => string.Equals(selector(e), value, StringComparison.OrdinalIgnoreCase),
            "<>" => e => !string.Equals(selector(e), value, StringComparison.OrdinalIgnoreCase),
            "LIKE" => e => selector(e).Contains(value, StringComparison.OrdinalIgnoreCase),
            _ => _ => false
        };
    }

    private static Func<Employee, bool> BuildDateMatcher(string field, string op, string raw_value)
    {
        if (op is not ("=" or "<>" or ">" or ">=" or "<" or "<="))
            throw new ArgumentException($"Trường ngày '{field}' chỉ hỗ trợ toán tử '=', '<>', '>', '>=', '<', '<='.");

        if (!DateTime.TryParseExact(raw_value, _date_formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime target_date))
            throw new ArgumentException($"Giá trị '{raw_value}' cho trường '{field}' không đúng định dạng ngày (ví dụ: 15/01/2025 hoặc 2025-01-15).");

        DateTime selector(Employee e) => field == nameof(Employee.DateOfBirth) ? e.DateOfBirth.Date : e.HireDate.Date;

        return op switch
        {
            "=" => e => selector(e) == target_date.Date,
            "<>" => e => selector(e) != target_date.Date,
            ">" => e => selector(e) > target_date.Date,
            ">=" => e => selector(e) >= target_date.Date,
            "<" => e => selector(e) < target_date.Date,
            "<=" => e => selector(e) <= target_date.Date,
            _ => _ => false
        };
    }

    private static Func<Employee, bool> BuildDecimalMatcher(string field, string op, string raw_value)
    {
        if (op is not ("=" or "<>" or ">" or ">=" or "<" or "<="))
            throw new ArgumentException($"Trường số '{field}' chỉ hỗ trợ toán tử '=', '<>', '>', '>=', '<', '<='.");

        string normalized = raw_value.Replace(",", string.Empty).Replace(".", string.Empty);
        bool parsed_invariant = decimal.TryParse(raw_value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal target_number);
        if (!parsed_invariant && !decimal.TryParse(raw_value, NumberStyles.Number, CultureInfo.CurrentCulture, out target_number))
        {
            if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out target_number))
                throw new ArgumentException($"Giá trị '{raw_value}' cho trường '{field}' phải là số hợp lệ.");
        }

        return op switch
        {
            "=" => e => e.CurrentBaseSalary == target_number,
            "<>" => e => e.CurrentBaseSalary != target_number,
            ">" => e => e.CurrentBaseSalary > target_number,
            ">=" => e => e.CurrentBaseSalary >= target_number,
            "<" => e => e.CurrentBaseSalary < target_number,
            "<=" => e => e.CurrentBaseSalary <= target_number,
            _ => _ => false
        };
    }
}
