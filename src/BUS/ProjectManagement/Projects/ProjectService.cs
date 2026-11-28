using System.Collections;
using System.Globalization;
using DAO.ProjectManagement.Projects;
using DTO.ProjectManagement.Projects;

namespace BUS.ProjectManagement.Projects;

// Xử lý hồ sơ và tìm kiếm dự án cho ProjectForm.cs, dùng IProjectDao.cs để đọc hoặc ghi dữ liệu.
public sealed class ProjectService
{
    private static readonly string[] _dateFormats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "M/d/yyyy"
    ];

    private readonly IProjectDao _dao;

    // TƯ DUY: Nhận DAO để khởi tạo service dự án.
    public ProjectService(IProjectDao dao)
    {
        // Bước 1: Lưu DAO để dùng cho các thao tác đọc và ghi.
        _dao = dao;
    }

    // TƯ DUY: Trả về danh sách dự án đã lưu.
    public Task<List<ProjectDto>> GetAllAsync()
    {
        // Bước 1: Chuyển yêu cầu lấy danh sách cho DAO.
        return _dao.GetAllAsync();
    }

    // TƯ DUY: Nhận hồ sơ và trả về Id dự án đã lưu.
    public async Task<int> SaveAsync(ProjectDto item)
    {
        // Bước 1: Kiểm tra các thuộc tính hồ sơ trước khi gửi cho DAO.
        ArgumentNullException.ThrowIfNull(item);
        ProjectValidation.RecordId(item.Id);
        item.Status = ProjectValidation.RequiredText(item.Status, "trạng thái", 50);
        item.Name = ProjectValidation.RequiredText(item.Name, "tên dự án", 200);
        item.Description = ProjectValidation.OptionalText(item.Description, "mô tả", 2000);
        ProjectValidation.PositiveId(item.DepartmentId, "phòng ban");
        ProjectValidation.PositiveId(item.ManagerId, "người quản lý");
        ProjectValidation.Number(item.Budget, "Ngân sách", ProjectValidation.MaximumMoney);
        ProjectValidation.Dates(item.StartDate, item.Deadline, item.EndDate);

        // Bước 2: Id bằng 0 là thêm mới, còn Id dương là cập nhật.
        if (item.Id == 0)
            return await _dao.InsertAsync(item);

        await _dao.UpdateAsync(item);
        return item.Id;
    }

    // TƯ DUY: Nhận Id dự án cần xóa, trả về tác vụ xóa.
    public Task DeleteAsync(int id)
    {
        // Bước 1: Kiểm tra Id trước khi gọi DAO.
        ProjectValidation.PositiveId(id, "bản ghi cần xóa");
        return _dao.DeleteAsync(id);
    }

    // TƯ DUY: Nhận danh sách và từ khóa, trả về dự án khớp.
    public List<ProjectDto> Search(ArrayList source, string keyword)
    {
        // Bước 1: Duyệt danh sách và xét từng trường hiển thị.
        // Tìm trên ArrayList trong BUS theo yêu cầu môn học.
        keyword = keyword.Trim();
        var result = new List<ProjectDto>();
        foreach (ProjectDto item in source)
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

    // TƯ DUY: Nhận danh sách và điều kiện, trả về các dự án thỏa bộ lọc.
    public List<ProjectDto> SearchAdvanced(ArrayList source, IReadOnlyList<ProjectSearchCondition> conditions)
    {
        // Bước 1: Khi chưa có điều kiện, giữ toàn bộ danh sách dự án nguồn.
        ArgumentNullException.ThrowIfNull(source);
        if (conditions == null || conditions.Count == 0)
        {
            return source.Cast<ProjectDto>().ToList();
        }

        // Bước 2: Kiểm tra giá trị của mọi điều kiện trước khi đọc các dòng.
        List<SearchComparison> comparisons = new List<SearchComparison>(conditions.Count);
        foreach (ProjectSearchCondition condition in conditions)
        {
            comparisons.Add(PrepareComparison(condition));
        }

        // Bước 3: Giữ các dự án khớp theo thứ tự dữ liệu nguồn.
        List<ProjectDto> matches = new List<ProjectDto>();
        foreach (object? entry in source)
        {
            ProjectDto? project = entry as ProjectDto;
            if (project != null && MatchesConditions(project, conditions, comparisons))
            {
                matches.Add(project);
            }
        }
        return matches;
    }

    // TƯ DUY: Nhận một dự án và điều kiện chuẩn bị sẵn, trả về kết quả ghép theo thứ tự nhập.
    private static bool MatchesConditions(ProjectDto project, IReadOnlyList<ProjectSearchCondition> conditions,
        List<SearchComparison> comparisons)
    {
        // Bước 1: Đánh giá điều kiện hiện tại rồi mới kết hợp với kết quả trước đó.
        bool matched = true;
        for (int index = 0; index < conditions.Count; index++)
        {
            bool current = MatchesComparison(project, comparisons[index]);
            string logic = (conditions[index].LogicalOperator ?? "AND").Trim().ToUpperInvariant();

            // Bước 2: Kết hợp điều kiện vừa đọc theo vị trí và toán tử.
            matched = CombineCondition(matched, current, logic, index == 0);
        }

        return matched;
    }

    // TƯ DUY: Nhận hai kết quả, toán tử và vị trí đầu tiên, trả về kết quả ghép.
    private static bool CombineCondition(bool previous, bool current, string logic, bool isFirst)
    {
        // Bước 1: Điều kiện đầu dùng kết quả trực tiếp hoặc phủ định với NOT.
        if (isFirst)
        {
            return logic == "NOT" ? !current : current;
        }

        // Bước 2: Các điều kiện sau ghép OR, NOT hoặc mặc định theo AND.
        if (logic == "OR")
        {
            return previous || current;
        }
        if (logic == "NOT")
        {
            return previous && !current;
        }
        return previous && current;
    }

    // TƯ DUY: Nhận điều kiện người dùng nhập, trả về phép so sánh đã đọc đúng kiểu.
    private static SearchComparison PrepareComparison(ProjectSearchCondition condition)
    {
        // Bước 1: Dọn khoảng trắng và yêu cầu có giá trị để tìm kiếm.
        SearchComparison comparison = new SearchComparison
        {
            FieldName = (condition.FieldName ?? string.Empty).Trim(),
            Operator = (condition.ComparisonOperator ?? "=").Trim().ToUpperInvariant(),
            Text = (condition.Value ?? string.Empty).Trim()
        };
        if (string.IsNullOrWhiteSpace(comparison.Text))
        {
            throw new ArgumentException($"Giá trị tìm kiếm cho trường '{comparison.FieldName}' không được để trống.");
        }

        // Bước 2: Đọc giá trị ngày hoặc số trước khi kiểm tra toán tử tương ứng.
        bool isRangeField = comparison.FieldName == "Budget" || IsDateField(comparison.FieldName);
        if (comparison.FieldName == "Budget")
        {
            comparison.Money = ParseBudget(comparison.Text);
        }
        else if (IsDateField(comparison.FieldName))
        {
            comparison.Day = ParseSearchDate(comparison.Text);
        }

        ValidateComparisonOperator(comparison.Operator, isRangeField, comparison.FieldName);
        return comparison;
    }

    // TƯ DUY: Nhận chuỗi ngân sách, trả về giá trị số đã kiểm tra.
    private static decimal ParseBudget(string value)
    {
        // Bước 1: Bỏ dấu phân nhóm trước khi đọc số theo định dạng chuẩn.
        string normalized = value.Replace(",", string.Empty).Replace(" ", string.Empty);
        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal budget))
        {
            throw new ArgumentException($"Giá trị '{value}' không phải số hợp lệ cho trường Ngân sách.");
        }
        return budget;
    }

    // TƯ DUY: Nhận chuỗi tìm kiếm ngày, trả về ngày theo định dạng được hỗ trợ.
    private static DateTime ParseSearchDate(string value)
    {
        // Bước 1: Thử các mẫu ngày rồi thử cách đọc theo văn hóa Việt Nam.
        if (!DateTime.TryParseExact(value, _dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) &&
            !DateTime.TryParse(value, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out date))
        {
            throw new ArgumentException($"Giá trị '{value}' không đúng định dạng ngày (dd/MM/yyyy hoặc yyyy-MM-dd).");
        }
        return date.Date;
    }

    // TƯ DUY: Nhận tên trường và trả về true nếu trường chứa ngày của dự án.
    private static bool IsDateField(string fieldName)
    {
        // Bước 1: Ba trường ngày dùng cùng quy tắc định dạng và toán tử.
        return fieldName == "StartDate" || fieldName == "Deadline" || fieldName == "EndDate";
    }

    // TƯ DUY: Nhận một dự án và phép so sánh, trả về true khi dự án khớp.
    private static bool MatchesComparison(ProjectDto project, SearchComparison comparison)
    {
        // Bước 1: So sánh số tiền hoặc ngày bằng thứ tự lớn nhỏ của hai giá trị.
        if (comparison.FieldName == "Budget")
        {
            return CompareOrder(project.Budget.CompareTo(comparison.Money), comparison.Operator);
        }

        if (IsDateField(comparison.FieldName))
        {
            DateTime? day = ReadProjectDate(project, comparison.FieldName);
            if (!day.HasValue)
            {
                return comparison.Operator == "<>";
            }

            return CompareOrder(day.Value.CompareTo(comparison.Day), comparison.Operator);
        }

        // Bước 2: Trường còn lại dùng phép so sánh văn bản.
        return CompareText(ReadProjectText(project, comparison.FieldName), comparison.Text, comparison.Operator);
    }

    // TƯ DUY: Nhận dự án và tên trường ngày, trả về phần ngày hoặc null khi chưa kết thúc.
    private static DateTime? ReadProjectDate(ProjectDto project, string fieldName)
    {
        // Bước 1: Chọn ngày bắt đầu, hạn hoặc ngày kết thúc theo trường đang lọc.
        switch (fieldName)
        {
            case "StartDate": return project.StartDate.Date;
            case "Deadline": return project.Deadline.Date;
            default: return project.EndDate?.Date;
        }
    }

    // TƯ DUY: Nhận dự án và trường văn bản, trả về nội dung hoặc báo lỗi tên trường.
    private static string ReadProjectText(ProjectDto project, string fieldName)
    {
        // Bước 1: Đọc đúng giá trị theo trường mà điều kiện yêu cầu.
        switch (fieldName)
        {
            case "Name": return project.Name;
            case "Status": return project.Status;
            case "DepartmentName": return project.DepartmentName;
            case "ManagerName": return project.ManagerName;
            case "Description": return project.Description;
            default: throw new ArgumentException($"Trường tìm kiếm '{fieldName}' không được hỗ trợ.");
        }
    }

    // TƯ DUY: Nhận toán tử và loại trường, báo lỗi nếu phép so sánh không hợp lệ.
    private static void ValidateComparisonOperator(string comparisonOperator, bool isRangeField, string fieldName)
    {
        // Bước 1: Ngày và ngân sách chấp nhận các phép so sánh thứ tự.
        if (isRangeField)
        {
            if (comparisonOperator != "=" && comparisonOperator != "<>" && comparisonOperator != ">" &&
                comparisonOperator != ">=" && comparisonOperator != "<" && comparisonOperator != "<=")
            {
                throw new ArgumentException($"Toán tử '{comparisonOperator}' không hợp lệ cho trường '{fieldName}'. Dùng =, <>, >, >=, < hoặc <=.");
            }
            return;
        }

        // Bước 2: Văn bản chấp nhận phép bằng, khác hoặc chứa.
        if (comparisonOperator != "=" && comparisonOperator != "<>" && comparisonOperator != "LIKE")
        {
            throw new ArgumentException($"Toán tử '{comparisonOperator}' không hợp lệ cho trường chữ '{fieldName}'. Dùng LIKE, = hoặc <>.");
        }
    }

    // TƯ DUY: Nhận thứ tự lớn nhỏ và toán tử, trả về kết quả so sánh.
    private static bool CompareOrder(int order, string comparisonOperator)
    {
        // Bước 1: So sánh thứ tự với 0 để biết hai giá trị bằng, nhỏ hơn hay lớn hơn.
        switch (comparisonOperator)
        {
            case "=": return order == 0;
            case "<>": return order != 0;
            case ">": return order > 0;
            case ">=": return order >= 0;
            case "<": return order < 0;
            case "<=": return order <= 0;
            default: return false;
        }
    }

    // TƯ DUY: Nhận hai chuỗi và toán tử, so sánh không phân biệt chữ hoa thường.
    private static bool CompareText(string actual, string target, string comparisonOperator)
    {
        // Bước 1: Dấu bằng hoặc khác so sánh toàn bộ nội dung.
        if (comparisonOperator == "=")
        {
            return actual.Equals(target, StringComparison.OrdinalIgnoreCase);
        }

        if (comparisonOperator == "<>")
        {
            return !actual.Equals(target, StringComparison.OrdinalIgnoreCase);
        }

        // Bước 2: Với LIKE, chỉ cần nội dung chứa từ khóa.
        return actual.Contains(target, StringComparison.OrdinalIgnoreCase);
    }

    // Lưu giá trị đã kiểm tra để SearchAdvanced dùng lại khi đánh giá từng dự án.
    private sealed class SearchComparison
    {
        public string FieldName { get; set; } = string.Empty;
        public string Operator { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime Day { get; set; }
        public decimal Money { get; set; }
    }
}
