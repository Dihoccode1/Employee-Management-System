using DAO;

namespace GUI;

public sealed partial class ProjectStatisticsForm
{
    private static string Selected(ComboBox box) => box.SelectedValue?.ToString() ?? "";
    private bool? Flag() => Selected(_flag_filter) switch { "true" => true, "false" => false, _ => null };
    private static decimal? Amount(TextBox box)
    {
        string text = box.Text.Trim();
        if (text.Length == 0) return null;
        var culture = text.Contains(',') || System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d{1,3}(\.\d{3})+$")
            ? System.Globalization.CultureInfo.GetCultureInfo("vi-VN") : System.Globalization.CultureInfo.InvariantCulture;
        if (decimal.TryParse(text, System.Globalization.NumberStyles.Number, culture, out decimal value)) return value;
        throw new ArgumentException("Cận lọc phải là số hợp lệ.");
    }

    private void BuildSpecificFilters(string type, StatisticsFilterOptions options)
    {
        void Choices(ComboBox box, List<LookupItem> items, string all)
        {
            box.BindingContext = new BindingContext();
            BindOptions(box, [new("", all), .. items.Select(item => new Option(item.Id, item.Name))]);
        }
        foreach (var box in new[] { _employee_filter, _manager_filter, _position_filter, _state_filter, _flag_filter })
            BindOptions(box, [new("", "Tất cả")]);
        Choices(_department_filter, options.Departments, "Tất cả phòng ban");
        Choices(_employee_filter, options.Employees, "Tất cả nhân viên");
        Choices(_manager_filter, options.Managers, "Tất cả người quản lý");
        Choices(_position_filter, options.Positions, "Tất cả chức vụ");
        BindOptions(_state_filter, [new("", "Tất cả trạng thái"), .. options.Statuses.Select(status => new Option(status, status))]);
        string yes = type == "EMPLOYEES" ? "Còn hoạt động" : type == "ATTENDANCE" ? "Có tăng ca" : "Có tiền phạt";
        string no = type == "EMPLOYEES" ? "Ngừng hoạt động" : type == "ATTENDANCE" ? "Không tăng ca" : "Không phạt";
        BindOptions(_flag_filter, [new("", "Tất cả"), new("true", yes), new("false", no)]);
        _amount_from.Clear(); _amount_to.Clear();
        // Các ô lọc được tái sử dụng; chỉ hủy nhãn/vùng bố cục cũ.
        foreach (Control control in _specific_filters.Controls.Cast<Control>().ToArray())
        {
            _specific_filters.Controls.Remove(control);
            if (control is Label) control.Dispose();
            else if (control is TableLayoutPanel range)
            {
                range.Controls.Remove(_amount_from); range.Controls.Remove(_amount_to); range.Dispose();
            }
        }
        int index = 0;
        void Field(string label, Control input)
        {
            input.Name = "StatisticsFilter" + label.TrimEnd(':').Replace(" ", "");
            AddFilter(_specific_filters, label, input, index % 2 * 2, index / 2); index++;
        }
        Field("Phòng ban:", _department_filter);
        if (type == "PROJECT") { Field("Quản lý:", _manager_filter); Field("Trạng thái:", _state_filter); }
        else if (type == "EMPLOYEES") { Field("Chức vụ:", _position_filter); Field("Hoạt động:", _flag_filter); }
        else
        {
            Field("Nhân viên:", _employee_filter);
            if (type != "ATTENDANCE") Field("Chi trả:", _state_filter);
            Field(type == "ATTENDANCE" ? "Tăng ca:" : "Tiền phạt:", _flag_filter);
        }
        if (type != "EMPLOYEES")
        {
            var range = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            range.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); range.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            range.Controls.Add(_amount_from, 0, 0); range.Controls.Add(_amount_to, 1, 0);
            Field(type == "PROJECT" ? "Ngân sách:" : type == "ATTENDANCE" ? "Ngày đi làm:" : "Thực nhận:", range);
        }
        _filter_report = type;
    }
}
