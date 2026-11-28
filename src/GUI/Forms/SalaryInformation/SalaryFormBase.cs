using System.Collections;
using BUS.HumanResources.Employees;
using BUS.SalaryInformation;
using DTO.HumanResources.Employees;
using DTO.ProjectManagement;
using DTO.SalaryInformation;
using GUI.Forms.Lookups;
using GUI.Forms.ProjectManagement;

namespace GUI.Forms.SalaryInformation;

// Bổ sung tra cứu nhân viên và bộ lọc số cho các form lương dựa trên ManagementFormBase.cs.
internal abstract class SalaryFormBase<T> : ManagementFormBase
{
    private readonly Func<T, string> _search_text;
    private readonly Func<T, decimal> _search_amount;
    private readonly string _amount_label;
    private ArrayList _records = new();
    private SalarySearchFilter _filter = new("", SalarySearchJoin.All, false, SalarySearchOperator.Equal, null);

    protected const decimal MaximumMoney = 9999999999999999.99m;

    // TƯ DUY: Nhận tiêu đề và cách chọn dữ liệu để khởi tạo form lương dùng chung.
    protected SalaryFormBase(string title, string amount_label, Func<T, string> search_text, Func<T, decimal> search_amount)
        : base(title, "05_SalaryInformation.sql")
    {
        // Bước 1: Chuẩn bị bộ lọc số và đăng ký nút tìm kiếm nâng cao.
        _amount_label = amount_label;
        _search_text = search_text;
        _search_amount = search_amount;
        AddButton("Tìm nâng cao", OpenSearchAsync);
    }

    // TƯ DUY: Cập nhật bộ lọc hoặc hiển thị danh sách theo bộ lọc hiện tại.
    protected override void ApplySearch()
    {
        // Bước 1: Đọc điều kiện nhập trên form rồi áp dụng theo quy tắc của service.
        var filter = _filter with { Keyword = SearchBox.Text };
        Grid.DataSource = SalaryInformationService.Search(_records, filter, _search_text, _search_amount);
    }

    // TƯ DUY: Nhận danh sách và cập nhật nguồn của bảng hoặc ô chọn.
    protected void SetRecords(List<T> records)
    {
        // Bước 1: Giữ Id đi cùng nội dung hiển thị để chọn đúng bản ghi.
        _records = new ArrayList(records);
    }

    // TƯ DUY: Nhận các tùy chọn và trả về control đã cấu hình.
    protected static TextBox TextBoxFor(int maximum)
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new() { MaxLength = maximum };
    }
    // TƯ DUY: Nhận các tùy chọn và trả về control đã cấu hình.
    protected static TextBox OutputBox()
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new() { ReadOnly = true };
    }
    // TƯ DUY: Nhận các tùy chọn và trả về control đã cấu hình.
    protected static NumericUpDown IntegerBox(int minimum, int maximum, int value)
    {
        // Bước 1: Đặt thuộc tính hiển thị và giới hạn nhập phù hợp với loại dữ liệu.
        return new() { Minimum = minimum, Maximum = maximum, Value = value };
    }

    // TƯ DUY: Nhận danh sách và cập nhật nguồn của bảng hoặc ô chọn.
    protected static void BindOptionalProjects(ComboBox box, List<LookupDto> projects)
    {
        // Bước 1: Giữ Id đi cùng nội dung hiển thị để chọn đúng bản ghi.
        var choices = new List<LookupDto> { new() { Id = 0, Name = "Không có dự án" } };
        choices.AddRange(projects);
        BindChoices(box, choices);
    }

    // TƯ DUY: Nhận service, ô hiển thị và hàm nhận Id, trả về nhóm chọn nhân viên.
    protected static Control EmployeeField(EmployeeService service, TextBox employee_name, Action<int> set_id)
    {
        // Bước 1: Gắn nút tra cứu vào ô hiển thị để cập nhật khi người dùng chọn.
        var row = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Height = 32 };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        employee_name.Dock = DockStyle.Fill;
        var lookup_button = new Button { Text = "…", Dock = DockStyle.Fill, AccessibleName = "Chọn nhân viên" };
        lookup_button.Click += async (_, _) => await ChooseEmployeeAsync(service, employee_name, set_id, row, lookup_button);
        row.Controls.Add(employee_name, 0, 0);
        row.Controls.Add(lookup_button, 1, 0);
        return row;
    }

    // TƯ DUY: Cập nhật bộ lọc hoặc hiển thị danh sách theo bộ lọc hiện tại.
    private Task OpenSearchAsync()
    {
        // Bước 1: Đọc điều kiện nhập trên form rồi áp dụng theo quy tắc của service.
        using var form = new SalarySearchForm(_amount_label, _filter);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _filter = form.Filter;
            ApplySearch();
            StartNewRecord();
        }

        return Task.CompletedTask;
    }

    // TƯ DUY: Mở hộp thoại nhân viên và ghi lại lựa chọn khi người dùng xác nhận.
    private static async Task ChooseEmployeeAsync(EmployeeService service, TextBox employee_name, Action<int> set_id,
        TableLayoutPanel row, Button lookup_button)
    {
        // Bước 1: Tạm khóa nút trong lúc tải danh sách và xử lý việc cửa sổ đã đóng.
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
    }
}
