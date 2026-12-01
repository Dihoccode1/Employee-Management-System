using System.Collections;
using BUS;
using DAO;

namespace GUI;

internal abstract class SalaryFormBase<T> : ActionManagementFormBase
{
    private readonly Func<T, string> _search_text;
    private readonly Func<T, decimal> _search_amount;
    private readonly TextBox _filter_keyword = new() { PlaceholderText = "Nhập mã, tên hoặc trạng thái..." };
    private readonly TextBox _filter_value = new() { PlaceholderText = "Không giới hạn" };
    private readonly ComboBox _comparison = ChoiceBox();
    private ArrayList _records = new();
    private SalarySearchFilter _filter = new("", SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);

    protected const decimal MaximumMoney = 9999999999999999.99m;

    protected SalaryFormBase(string title, string amount_label, Func<T, string> search_text, Func<T, decimal> search_amount)
        : base(title, title.Replace("Thông tin ", "").ToLowerInvariant())
    {
        _search_text = search_text;
        _search_amount = search_amount;
        _advanced_search.HintText = "Bỏ trống mục không cần lọc. Chọn phép so sánh cho " + amount_label.ToLowerInvariant() + ".";
        _comparison.DisplayMember = nameof(ComparisonChoice.Label);
        _comparison.DataSource = new[]
        {
            new ComparisonChoice(SalarySearchOperator.Equal, "="), new(SalarySearchOperator.NotEqual, "<>"),
            new(SalarySearchOperator.Greater, ">"), new(SalarySearchOperator.GreaterOrEqual, ">="),
            new(SalarySearchOperator.Less, "<"), new(SalarySearchOperator.LessOrEqual, "<=")
        };
        _advanced_search.AddField("Từ khóa:", _filter_keyword);
        _advanced_search.AddField("So sánh:", _comparison);
        _advanced_search.AddField(amount_label + ":", _filter_value);
    }

    protected override void ApplySearch()
    {
        var filtered = SalarySearch.Search(_records, _filter, _search_text, _search_amount);
        var quick = new SalarySearchFilter(_search_box.Text, SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);
        _grid.DataSource = SalarySearch.Search(new ArrayList(filtered), quick, _search_text, _search_amount);
    }

    protected void SetRecords(List<T> records) => _records = new ArrayList(records);

    protected static TextBox TextBoxFor(int maximum) => new() { MaxLength = maximum };
    protected static TextBox OutputBox() => new() { ReadOnly = true };
    protected static NumericUpDown IntegerBox(int minimum, int maximum, int value) =>
        new() { Minimum = minimum, Maximum = maximum, Value = value };

    protected static void BindOptionalProjects(ComboBox box, List<Lookup> projects)
    {
        var choices = new List<Lookup> { new() { Id = string.Empty, Name = "Không có dự án" } };
        choices.AddRange(projects);
        BindChoices(box, choices);
    }

    protected Control EmployeeField(EmployeeService service, TextBox employee_name, Action<string> set_id)
    {
        var row = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Height = 32 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        employee_name.Dock = DockStyle.Fill;
        var lookup_button = new Button { Text = "…", Dock = DockStyle.Fill, AccessibleName = "Chọn nhân viên" };
        lookup_button.Click += async (_, _) => await RunAsync(async () =>
        {
            lookup_button.Enabled = false;
            try
            {
                using var form = new EmployeeLookupForm(service, await service.GetAllAsync());
                if (row.IsDisposed || form.ShowDialog(row.FindForm()) != DialogResult.OK)
                    return;

                Employee? employee = EmployeeLookupForm.TakeSelection();
                if (employee is null)
                    return;

                set_id(employee.Id);
                employee_name.Text = $"{employee.Id} - {employee.FullName}";
            }
            catch (Exception) when (row.IsDisposed)
            {
            }
            catch (Exception)
            {
                MessageBox.Show(row.FindForm(), "Không thể tải danh sách nhân viên.", "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!lookup_button.IsDisposed)
                    lookup_button.Enabled = true;
            }
        });
        row.Controls.Add(employee_name, 0, 0);
        row.Controls.Add(lookup_button, 1, 0);
        return row;
    }

    protected override void SetAdvancedFilter()
    {
        var filter = new SalarySearchFilter(_filter_keyword.Text,
            _advanced_search.MatchAny ? SalarySearchJoin.Any : SalarySearchJoin.All,
            _advanced_search.ExcludeMatches,
            (_comparison.SelectedItem as ComparisonChoice)?.Operator ?? SalarySearchOperator.Equal,
            AdvancedSearchPanel.ReadNumber(_filter_value, "Giá trị cần tìm"));
        _ = SalarySearch.Search(_records, filter, _search_text, _search_amount);
        _filter = filter;
    }

    protected override void ClearAdvancedFilter() =>
        _filter = new("", SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);

    private sealed record ComparisonChoice(SalarySearchOperator Operator, string Label);
}
