using System.Collections;
using System.Globalization;
using DAO;

namespace BUS;

public sealed class ProjectBUS
{
    public Task<List<ProjectMember>> GetMembersAsync(string project_id) => _dao.GetMembersAsync(project_id);
    public Task<List<ProjectTask>> GetTasksAsync(string project_id) => _dao.GetTasksAsync(project_id);
    private static readonly string[] _date_formats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "M/d/yyyy"
    ];

    private readonly IProjectDAO _dao;

    public ProjectBUS(IProjectDAO dao)
    {
        _dao = dao;
    }

    public Task<List<Project>> GetAllAsync()
    {
        return _dao.GetAllAsync();
    }

    public Task<string> GetNextIdPreviewAsync() => _dao.GetNextIdPreviewAsync();

    public List<Project> SearchFiltered(ArrayList source, ProjectSearchFilter filter)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.BudgetFrom.HasValue) ProjectValidation.Number(filter.BudgetFrom.Value, "Ngân sách từ", ProjectValidation.MaximumMoney);
        if (filter.BudgetTo.HasValue) ProjectValidation.Number(filter.BudgetTo.Value, "Ngân sách đến", ProjectValidation.MaximumMoney);
        if (filter.BudgetFrom > filter.BudgetTo)
            throw new ArgumentException("Ngân sách từ không được lớn hơn Ngân sách đến.");
        if (filter.StartFrom?.Date > filter.StartTo?.Date)
            throw new ArgumentException("Ngày bắt đầu từ không được sau ngày đến.");
        var criteria = new List<Func<Project, bool>>();
        string id = filter.Id.Trim(), name = filter.Name.Trim(), status = filter.Status.Trim();
        string department_id = filter.DepartmentId.Trim(), manager_id = filter.ManagerId.Trim();
        string description = filter.Description.Trim();
        if (id.Length > 0) criteria.Add(item => item.Id.Contains(id, StringComparison.OrdinalIgnoreCase));
        if (name.Length > 0) criteria.Add(item => item.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (status.Length > 0) criteria.Add(item => filter.ExactMatch?string.Equals(item.Status,status,StringComparison.OrdinalIgnoreCase):item.Status.Contains(status, StringComparison.OrdinalIgnoreCase));
        if (description.Length > 0) criteria.Add(item => item.Description.Contains(description, StringComparison.OrdinalIgnoreCase));
        if (department_id.Length > 0) criteria.Add(item => item.DepartmentId == department_id);
        if (manager_id.Length > 0) criteria.Add(item => item.ManagerId == manager_id);
        // Hai cận của cùng một khoảng luôn được xét cùng nhau, kể cả khi chọn OR.
        if (filter.BudgetFrom.HasValue || filter.BudgetTo.HasValue)
            criteria.Add(item => (!filter.BudgetFrom.HasValue || item.Budget >= filter.BudgetFrom.Value)
                && (!filter.BudgetTo.HasValue || item.Budget <= filter.BudgetTo.Value));
        if (filter.StartFrom.HasValue || filter.StartTo.HasValue)
            criteria.Add(item => (!filter.StartFrom.HasValue || item.StartDate.Date >= filter.StartFrom.Value.Date)
                && (!filter.StartTo.HasValue || item.StartDate.Date <= filter.StartTo.Value.Date));
        if (filter.ExcludeMatches && criteria.Count == 0)
            throw new ArgumentException("Nhập ít nhất một tiêu chí trước khi chọn loại trừ.");
        return source.OfType<Project>().Where(item =>
        {
            bool matches = criteria.Count == 0 || (filter.MatchAny ? criteria.Any(test => test(item)) : criteria.All(test => test(item)));
            return filter.ExcludeMatches ? !matches : matches;
        }).ToList();
    }

    public async Task<string> SaveAsync(Project item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        if(string.IsNullOrEmpty(item.Id))
        {
            if(item.EndDate is DateTime end) CreationPeriodValidation.Day(end,"Ngày kết thúc dự án");
        }
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        item.Name = ProjectValidation.RequiredText(item.Name, "tên dự án", 200);
        item.Description = ProjectValidation.OptionalText(item.Description, "mô tả", 2000);
        ProjectValidation.PositiveId(item.DepartmentId, "phòng ban");
        ProjectValidation.PositiveId(item.ManagerId, "người quản lý");
        ProjectValidation.Number(item.Budget, "Ngân sách", ProjectValidation.MaximumMoney);
        ProjectValidation.Dates(item.StartDate, item.Deadline, item.EndDate);

        // Mã rỗng là thêm mới; mã đã có xác định bản ghi cần cập nhật.
        if (string.IsNullOrEmpty(item.Id))
            return await _dao.AddAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    public Task DeleteAsync(string id)
    {
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    public List<Project> Search(ArrayList source, string keyword)
    {
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        keyword = keyword.Trim();
        var result = new List<Project>();
        foreach (Project item in source)
        {
            if (item.Id.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Status.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.DepartmentName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                item.ManagerName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                result.Add(item);
        }
        return result;
    }

    /// <summary>Tìm kiếm nâng cao trên ArrayList với các điều kiện AND, OR, NOT và toán tử ngày/số.</summary>
    public List<Project> SearchAdvanced(ArrayList source, IReadOnlyList<ProjectSearchCondition> conditions)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (conditions is null || conditions.Count == 0)
            return source.Cast<Project>().ToList();

        // Kiểm tra định dạng toàn bộ điều kiện trước khi lọc.
        var parsed_predicates = new List<Func<Project, bool>>(conditions.Count);
        foreach (ProjectSearchCondition condition in conditions)
            parsed_predicates.Add(BuildConditionPredicate(condition));

        var result = new List<Project>();
        foreach (object? instance in source)
        {
            if (instance is not Project item)
                continue;

            bool matched = true;
            for (int i = 0; i < conditions.Count; i++)
            {
                bool current = parsed_predicates[i](item);
                string logic = (conditions[i].LogicalOperator ?? "AND").Trim().ToUpperInvariant();
                if (i == 0)
                {
                    matched = logic == "NOT" ? !current : current;
                }
                else
                {
                    matched = logic switch
                    {
                        "OR" => matched || current,
                        "NOT" => matched && !current,
                        _ => matched && current
                    };
                }
            }

            if (matched)
                result.Add(item);
        }
        return result;
    }

    private static Func<Project, bool> BuildConditionPredicate(ProjectSearchCondition condition)
    {
        string field = (condition.FieldName ?? string.Empty).Trim();
        string op = (condition.ComparisonOperator ?? "=").Trim().ToUpperInvariant();
        string raw_value = (condition.Value ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(raw_value))
            throw new ArgumentException($"Giá trị tìm kiếm cho trường '{field}' không được để trống.");

        if (field is "Budget")
        {
            string normalized = raw_value.Replace(",", string.Empty).Replace(" ", string.Empty);
            if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal target_money))
                throw new ArgumentException($"Giá trị '{raw_value}' không phải số hợp lệ cho trường Ngân sách.");

            ValidateComparisonOperator(op, is_range_field: true, field);
            return item => CompareDecimal(item.Budget, target_money, op);
        }

        if (field is "StartDate" or "Deadline" or "EndDate")
        {
            if (!DateTime.TryParseExact(raw_value, _date_formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime target_date) &&
                !DateTime.TryParse(raw_value, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out target_date))
                throw new ArgumentException($"Giá trị '{raw_value}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");

            ValidateComparisonOperator(op, is_range_field: true, field);
            return item =>
            {
                DateTime? actual = field switch
                {
                    "StartDate" => item.StartDate.Date,
                    "Deadline" => item.Deadline.Date,
                    _ => item.EndDate?.Date
                };
                if (!actual.HasValue)
                    return op == "<>";
                return CompareDate(actual.Value, target_date.Date, op);
            };
        }

        ValidateComparisonOperator(op, is_range_field: false, field);
        return item =>
        {
            string actual_text = field switch
            {
                "Name" => item.Name,
                "Status" => item.Status,
                "DepartmentName" => item.DepartmentName,
                "ManagerName" => item.ManagerName,
                "Description" => item.Description,
                _ => throw new ArgumentException($"Trường tìm kiếm '{field}' không được hỗ trợ.")
            };
            return CompareText(actual_text, raw_value, op);
        };
    }

    private static void ValidateComparisonOperator(string op, bool is_range_field, string field)
    {
        if (is_range_field)
        {
            if (op is not ("=" or "<>" or ">" or ">=" or "<" or "<="))
                throw new ArgumentException($"Toán tử '{op}' không hợp lệ cho trường '{field}'. Dùng =, <>, >, >=, < hoặc <=.");
            return;
        }

        if (op is not ("=" or "<>" or "LIKE"))
            throw new ArgumentException($"Toán tử '{op}' không hợp lệ cho trường chữ '{field}'. Dùng LIKE, = hoặc <>.");
    }

    private static bool CompareDecimal(decimal actual, decimal target, string op) => op switch
    {
        "=" => actual == target,
        "<>" => actual != target,
        ">" => actual > target,
        ">=" => actual >= target,
        "<" => actual < target,
        "<=" => actual <= target,
        _ => false
    };

    private static bool CompareDate(DateTime actual, DateTime target, string op) => op switch
    {
        "=" => actual == target,
        "<>" => actual != target,
        ">" => actual > target,
        ">=" => actual >= target,
        "<" => actual < target,
        "<=" => actual <= target,
        _ => false
    };

    private static bool CompareText(string actual, string target, string op) => op switch
    {
        "=" => actual.Equals(target, StringComparison.OrdinalIgnoreCase),
        "<>" => !actual.Equals(target, StringComparison.OrdinalIgnoreCase),
        _ => actual.Contains(target, StringComparison.OrdinalIgnoreCase)
    };
}
