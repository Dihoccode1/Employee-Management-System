using System.Globalization;
using System.Text.RegularExpressions;
using BUS;
using DAO;

namespace GUI;

internal sealed partial class PayrollForm
{
    private readonly TextBox keyword_filter = new() { PlaceholderText = "Mã lương, tên, mã công hoặc lý do...", Name = "FilterKeyword" };
    private readonly TextBox employee_id_filter = new() { PlaceholderText = "Mã hoặc một phần mã NV", Name = "FilterEmployeeId" };
    private readonly ComboBox reason_filter = ChoiceBox();
    private readonly TextBox year_filter = new() { PlaceholderText = "Tất cả năm", MaxLength = 4, Name = "FilterYear" };
    private readonly ComboBox month_filter = ChoiceBox();
    private readonly ComboBox quarter_filter = ChoiceBox();
    private readonly ComboBox status_filter = ChoiceBox();
    private readonly ComboBox has_penalty_filter = ChoiceBox();
    private readonly TextBox penalty_from_filter = new() { PlaceholderText = "Từ", Name = "FilterPenaltyFrom" };
    private readonly TextBox penalty_to_filter = new() { PlaceholderText = "Đến", Name = "FilterPenaltyTo" };
    private readonly TextBox salary_from_filter = new() { PlaceholderText = "Từ", Name = "FilterSalaryFrom" };
    private readonly TextBox salary_to_filter = new() { PlaceholderText = "Đến", Name = "FilterSalaryTo" };
    private PayrollSearchFilter payroll_filter = new();
    private bool payroll_load_failed;

    private void InitializePayrollFilter()
    {
        void SelectItem(ComboBox o, string name, List<LookupItem> items)
        {
            o.Name = name;
            o.BindingContext = new BindingContext();
            BindChoices(o, items); o.SelectedIndex = 0;
        }
        SelectItem(month_filter, "FilterMonth", [new() { Id = "", Name = "Tất cả tháng" },
            .. Enumerable.Range(1,12).Select(n => new LookupItem { Id = n.ToString(), Name = "Tháng " + n })]);
        SelectItem(quarter_filter, "FilterQuarter", [new() { Id = "", Name = "Tất cả quý" },
            .. Enumerable.Range(1,4).Select(n => new LookupItem { Id = n.ToString(), Name = "Quý " + n })]);
        SelectItem(status_filter, "FilterStatus", [new() { Id = "", Name = "Tất cả trạng thái" }]);
        SelectItem(reason_filter, "FilterPenaltyReason", [new() { Id = "", Name = "Tất cả lý do" }]);
        reason_filter.DropDownWidth = 460;
        SelectItem(has_penalty_filter, "FilterHasPenalty", [new() { Id = "", Name = "Tất cả" }, new() { Id = "co", Name = "Có tiền phạt" }, new() { Id = "khong", Name = "Không phạt" }]);
        _advanced_search.HintText = "Tìm kiếm nâng cao";
        _advanced_search.AddField("Từ khóa:",keyword_filter);
        _advanced_search.AddField("Trạng thái:",status_filter);
        _advanced_search.AddField("Tháng:",month_filter);
        _advanced_search.AddField("Năm:",year_filter);
        _advanced_search.AddField("Quý:",quarter_filter);
        _advanced_search.AddField("Tình trạng phạt:",has_penalty_filter);
        _advanced_search.AddField("Mã nhân viên:",employee_id_filter);
        _advanced_search.AddField("Lý do phạt:",reason_filter);
        _advanced_search.AddField("Tiền phạt từ/đến:", CreateFilterRange(penalty_from_filter,penalty_to_filter,"KhoangTienPhat"));
        _advanced_search.AddField("Thực nhận từ/đến:", CreateFilterRange(salary_from_filter,salary_to_filter,"KhoangLuongThucNhan"));
    }

    private static Control CreateFilterRange(TextBox from, TextBox to, string name)
    {
        var interval = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Name = name };
        interval.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        interval.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,24));
        interval.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        from.Dock = to.Dock = DockStyle.Fill;
        from.Margin = to.Margin = Padding.Empty;
        interval.Controls.Add(from,0,0);
        interval.Controls.Add(new Label { Text = "–", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter },1,0);
        interval.Controls.Add(to,2,0);
        return interval;
    }

    private void LoadStatusFilter(List<Payroll> payroll_records)
    {
        string selected = ChoiceId(status_filter);
        var names = payroll_records.Select(b => b.Status.Trim()).Where(t => t.Length > 0)
            .Append(selected).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        BindChoices(status_filter, [new() { Id = "", Name = "Tất cả trạng thái" },
            .. names.Select(t => new LookupItem { Id = t, Name = t })]);
        status_filter.SelectedValue = selected;
    }

    private void BindChoices()
    {
        string selected = ChoiceId(reason_filter);
        var choice = new List<LookupItem> { new() { Id = "", Name = "Tất cả lý do" } };
        choice.AddRange(penalty_rules.Select(q => new LookupItem { Id = q.Id, Name = $"{q.Id} - {q.Name}" }));
        choice.Add(new() { Id = "nhieu", Name = "Nhiều lỗi trong kỳ" });
        choice.Add(new() { Id = "khac", Name = "Khác / không gắn quy định" });
        if (selected.Length > 0 && !choice.Any(c => c.Id == selected))
            choice.Add(new() { Id = selected, Name = selected + " (đã chọn trước đó)" });
        BindChoices(reason_filter,choice);
        reason_filter.SelectedValue = selected;
    }

    protected override void ApplySearch()
    {
        if (IsAddMode && _company_panel is not null) RenderCompanyRows();
        else _grid.DataSource = ApplyEmployeeQuickSearch(PayrollSearchBUS.Search(Records, payroll_filter));
    }

    protected override void SetAdvancedFilter()
    {
        int? Integer(string text_value, string label)
        {
            if (string.IsNullOrWhiteSpace(text_value)) return null;
            if (int.TryParse(text_value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int number)) return number;
            throw new ArgumentException(label + " phải là số nguyên hợp lệ.");
        }
        var new_value = new PayrollSearchFilter
        {
            Keyword = keyword_filter.Text, EmployeeId = employee_id_filter.Text, Status = ChoiceId(status_filter),
            PenaltyReason = ChoiceId(reason_filter) switch { "" => PenaltyReasonMatchMode.All, "nhieu" => PenaltyReasonMatchMode.MultipleReasons,
                "khac" => PenaltyReasonMatchMode.Other, _ => PenaltyReasonMatchMode.AccordingToRule },
            PenaltyRuleId = ChoiceId(reason_filter),
            Month = Integer(ChoiceId(month_filter),"Tháng"), Year = Integer(year_filter.Text,"Năm"), Quarter = Integer(ChoiceId(quarter_filter),"Quý"),
            HasPenalty = ChoiceId(has_penalty_filter) switch { "co" => true, "khong" => false, _ => null },
            PenaltyFrom = ReadFilterValue(penalty_from_filter,"Tiền phạt từ"), PenaltyTo = ReadFilterValue(penalty_to_filter,"Tiền phạt đến"),
            NetSalaryFrom = ReadFilterValue(salary_from_filter,"Lương thực nhận từ"), NetSalaryTo = ReadFilterValue(salary_to_filter,"Lương thực nhận đến"),
            Join = _advanced_search.MatchAny ? SalarySearchJoin.Any : SalarySearchJoin.All,
            Negate = _advanced_search.ExcludeMatches
        };
        _ = PayrollSearchBUS.Search(Records,new_value);
        payroll_filter = new_value;
    }

    protected override void ClearAdvancedFilter() => payroll_filter = new();

    private static decimal? ReadFilterValue(TextBox o, string label)
    {
        string text_value = o.Text.Trim();
        if (text_value.Length == 0) return null;
        // Nhận 100.000 / 100.000,25 theo tiếng Việt, và 100000.25 khi nhập số thập phân dạng máy.
        var culture = text_value.Contains(',') || Regex.IsMatch(text_value,@"^-?\d{1,3}(\.\d{3})+$")
            ? CultureInfo.GetCultureInfo("vi-VN") : CultureInfo.InvariantCulture;
        if (decimal.TryParse(text_value,NumberStyles.Number,culture,out decimal number)) return number;
        o.Focus(); throw new ArgumentException(label + " phải là số hợp lệ.");
    }
}
