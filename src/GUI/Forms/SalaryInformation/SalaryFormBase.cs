using System.Collections;
using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.HumanResources.Employees;
using DTO.ProjectManagement;
using DTO.SalaryInformation;
using GUI.Forms.Lookups;
using GUI.Forms.ProjectManagement;

namespace GUI.Forms.SalaryInformation;

internal abstract class SalaryFormBase<T> : ManagementFormBase
{
    private readonly Func<T, string> _search_text;
    private readonly Func<T, decimal> _search_amount;
    private readonly string _amount_label;
    private ArrayList _records = new();
    private SalarySearchFilter _filter = new("", SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);

    protected const decimal MaximumMoney = 9999999999999999.99m;

    protected SalaryFormBase(string title, string amount_label, Func<T, string> search_text, Func<T, decimal> search_amount)
        : base(title, "05_SalaryInformation.sql")
    {
        _amount_label = amount_label;
        _search_text = search_text;
        _search_amount = search_amount;
        AddButton("Tìm nâng cao", OpenSearchAsync);
    }

    protected override void ApplySearch()
    {
        var filter = _filter with { Keyword = SearchBox.Text };
        Grid.DataSource = SalaryInformationService.Search(_records, filter, _search_text, _search_amount);
    }

    protected void SetRecords(List<T> records) => _records = new ArrayList(records);

    protected static TextBox TextBoxFor(int maximum) => new() { MaxLength = maximum };
    protected static TextBox OutputBox() => new() { ReadOnly = true };
    protected static NumericUpDown IntegerBox(int minimum, int maximum, int value) =>
        new() { Minimum = minimum, Maximum = maximum, Value = value };

    protected static void BindOptionalProjects(ComboBox box, List<LookupDto> projects)
    {
        var choices = new List<LookupDto> { new() { Id = 0, Name = "Không có dự án" } };
        choices.AddRange(projects);
        BindChoices(box, choices);
    }

    protected static Control EmployeeField(EmployeeService service, TextBox employee_name, Action<int> set_id)
    {
        var row = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Height = 32 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        employee_name.Dock = DockStyle.Fill;
        var lookup_button = new Button { Text = "…", Dock = DockStyle.Fill, AccessibleName = "Chọn nhân viên" };
        lookup_button.Click += async (_, _) =>
        {
            lookup_button.Enabled = false;
            try
            {
                using var form = new EmployeeLookupForm(service, await service.GetAllAsync());
                if (row.IsDisposed || form.ShowDialog(row.FindForm()) != DialogResult.OK)
                    return;

                EmployeeDto? employee = EmployeeLookupForm.TakeSelection();
                if (employee is null)
                    return;

                set_id(employee.Id);
                employee_name.Text = $"{employee.EmployeeCode} - {employee.FullName}";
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
        };
        row.Controls.Add(employee_name, 0, 0);
        row.Controls.Add(lookup_button, 1, 0);
        return row;
    }

    private Task OpenSearchAsync()
    {
        using var form = new SalarySearchForm(_amount_label, _filter);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _filter = form.Filter;
            ApplySearch();
            StartNewRecord();
        }

        return Task.CompletedTask;
    }
}
