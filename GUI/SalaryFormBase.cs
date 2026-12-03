using System.Collections;
using BUS;
using DAO;

namespace GUI;

internal abstract class SalaryFormBase<T> : ActionManagementFormBase
{
    private readonly SalaryFilterBuilder<T>? filter_builder;
    private ArrayList _records = new();
    protected ArrayList Records => _records;
    private SalaryInfoSearchFilter filter = new();
    private readonly EmployeeQuickSearch? _employee_quick_search;

    protected const decimal MaximumMoney = 9999999999999999.99m;

    protected SalaryFormBase(string title, bool use_shared_filter = true)
        : base(title, title.Replace("Thông tin ", "").ToLowerInvariant())
    {
        if (EmployeeQuickSearchBUS.Supports<T>())
            _employee_quick_search = new EmployeeQuickSearch(_search_box);
        if (!use_shared_filter) return;
        filter_builder=new SalaryFilterBuilder<T>(_advanced_search);
    }

    protected override void ApplySearch() => _grid.DataSource = SearchRecords();

    protected List<T> SearchRecords() => ApplyEmployeeQuickSearch(SalaryInfoSearchBUS.Search<T>(
        _records, filter, _employee_quick_search is null ? _search_box.Text : ""));

    protected List<T> ApplyEmployeeQuickSearch(List<T> records) => _employee_quick_search is null ? records
        : EmployeeQuickSearchBUS.Search(records, _search_box.Text, _employee_quick_search.SelectedEmployeeId);

    protected void SetRecords(List<T> records)
    {
        _records=new ArrayList(records);
        _employee_quick_search?.SetEmployees(EmployeeQuickSearchBUS.GetEmployees(records));
        filter_builder?.LoadChoices(records);
    }

    protected void AddDetailsButton(Action<T> open_details)
    {
        var button=AddActionButton("Xem chi tiết",()=>
        {
            if(_grid.Enabled && _grid.SelectedRows.Count==1 && _grid.CurrentRow?.DataBoundItem is T item)
                open_details(item);
        });
        button.Name="ViewDetails"+typeof(T).Name;
        void Update() => button.Enabled=_grid.Enabled && _grid.SelectedRows.Count==1 && _grid.CurrentRow?.DataBoundItem is T;
        _grid.SelectionChanged+=(_,_)=>Update();
        _grid.CurrentCellChanged+=(_,_)=>Update();
        _grid.EnabledChanged+=(_,_)=>Update();
        _grid.DataBindingComplete+=(_,_)=>Update();
        Update();
    }

    protected static TextBox TextBoxFor(int maximum) => new() { MaxLength = maximum };
    protected static TextBox OutputBox() => new() { ReadOnly = true };
    protected static NumericUpDown IntegerBox(int minimum, int maximum, int value) =>
        new() { Minimum = minimum, Maximum = maximum, Value = value };

    protected static void BindOptionalProjects(ComboBox box, List<LookupItem> projects)
    {
        var choices = new List<LookupItem> { new() { Id = string.Empty, Name = "Không có dự án" } };
        choices.AddRange(projects);
        BindChoices(box, choices);
    }

    protected Control EmployeeField(EmployeeBUS service, TextBox employee_name, Action<string> set_id)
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

                Employee? emp = EmployeeLookupForm.TakeSelection();
                if (emp is null)
                    return;

                set_id(emp.Id);
                employee_name.Text = $"{emp.Id} - {emp.FullName}";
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
        var new_value=filter_builder!.Read(_advanced_search.MatchAny,_advanced_search.ExcludeMatches);
        _=SalaryInfoSearchBUS.Search<T>(_records,new_value);
        filter=new_value;
    }

    protected override void ClearAdvancedFilter() =>
        filter = new();
}
