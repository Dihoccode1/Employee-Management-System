using System.Collections;
using BUS;
using DAO;

namespace GUI;

public sealed class EmployeeLookupForm : Form
{
    private readonly EmployeeBUS _employee_service;
    private readonly ArrayList _employees;
    private readonly TextBox _search_box = new() { Dock = DockStyle.Top, PlaceholderText = "Tìm theo mã hoặc họ tên" };
    private readonly ListView _employee_list = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false
    };
    private readonly bool _show_membership;

    public EmployeeLookupForm(EmployeeBUS employee_service, List<Employee> employees,
        string? title = null, string? selection_hint = null, bool show_membership = false)
    {
        _show_membership = show_membership;
        Name = "EmployeeLookup";
        _search_box.Name = "EmployeeLookupSearch";
        _employee_list.Name = "EmployeeLookupList";
        _employee_service = employee_service;
        _employees = new ArrayList(employees);
        // Xóa lựa chọn cũ mỗi lần mở lại form tra cứu.
        LookupSelectionStore.SetEmployee(null);

        Text = title ?? "Chọn nhân viên";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(show_membership ? 920 : 580, 440);
        MinimumSize = new Size(show_membership ? 740 : 480, 340);
        ShowInTaskbar = false;
        _employee_list.Columns.Add("Mã nhân viên", 140);
        _employee_list.Columns.Add("Họ tên", show_membership ? 260 : 390);
        if (show_membership)
        {
            _employee_list.Columns.Add("Phòng ban hiện tại", 240);
            _employee_list.Columns.Add("Chức vụ hiện tại", 230);
        }

        var select_button = new Button { Name = "ConfirmEmployeeSelection", Text = "Chọn", Dock = DockStyle.Fill, Enabled = false };
        select_button.Click += (_, _) => ConfirmSelection();
        _employee_list.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left && _employee_list.HitTest(args.Location).Item is not null) ConfirmSelection();
        };
        _employee_list.SelectedIndexChanged += (_, _) => select_button.Enabled = _employee_list.SelectedItems.Count == 1;
        _search_box.TextChanged += (_, _) => RenderEmployees();
        AcceptButton = select_button;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, string.IsNullOrEmpty(selection_hint) ? 0 : 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.Controls.Add(new Label { Text = selection_hint ?? "", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(24, 90, 140) }, 0, 0);
        _search_box.Dock = DockStyle.Fill;
        layout.Controls.Add(_search_box, 0, 1);
        layout.Controls.Add(_employee_list, 0, 2);
        layout.Controls.Add(select_button, 0, 3);
        Controls.Add(layout);
        RenderEmployees();
        TableColumnLayout.Apply(this);
    }

    // Form gọi lấy kết quả một lần qua KhoLuaChonTraCuu (static). Lần mở tiếp theo không dùng lại lựa chọn cũ.
    public static Employee? TakeSelection() => LookupSelectionStore.TakeEmployee();

    private void ConfirmSelection()
    {
        if (_employee_list.SelectedItems.Count != 1)
            return;

        LookupSelectionStore.SetEmployee((Employee)_employee_list.SelectedItems[0].Tag!);
        DialogResult = DialogResult.OK;
    }

    private void RenderEmployees()
    {
        _employee_list.BeginUpdate();
        try
        {
            _employee_list.Items.Clear();
            foreach (Employee emp in _employee_service.Search(_employees, _search_box.Text))
            {
                emp.SynchronizeFullName();
                string[] columns = _show_membership
                    ? [emp.Id, emp.FullName, emp.DepartmentName, emp.PositionName] : [emp.Id, emp.FullName];
                _employee_list.Items.Add(new ListViewItem(columns)
                {
                    Tag = emp
                });
            }
        }
        finally
        {
            _employee_list.EndUpdate();
        }
    }
}
