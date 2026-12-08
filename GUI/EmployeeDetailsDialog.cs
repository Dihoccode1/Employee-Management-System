using System.Globalization;
using DAO;

namespace GUI;

// Hộp thoại chỉ đọc hiển thị toàn bộ thông tin chi tiết của một nhân viên.
// Dùng chung cho Hồ sơ nhân viên, Phòng ban (Main–Sub) và Chức vụ (Main–Sub).
internal sealed class EmployeeDetailsDialog : Form
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("vi-VN");
    private readonly RecordDetailsReport _pdf_report;
    private RecordDetailsSection? _report_section;

    private readonly DataGridView _grid = new()
    {
        Name = "EmployeeDetailsContent",
        Dock = DockStyle.Fill,
        ReadOnly = true,
        RowHeadersVisible = false,
        ColumnHeadersVisible = false,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToOrderColumns = false,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None,
        SelectionMode = DataGridViewSelectionMode.CellSelect,
        MultiSelect = false,
        ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText,
        DefaultCellStyle = new DataGridViewCellStyle
        {
            WrapMode = DataGridViewTriState.True,
            Padding = new Padding(8),
            BackColor = Color.White
        },
        AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(246, 249, 251)
        }
    };

    public EmployeeDetailsDialog(Employee employee)
    {
        ArgumentNullException.ThrowIfNull(employee);
        employee.SynchronizeFullName();
        _pdf_report = new RecordDetailsReport
        {
            RecordId = employee.Id, Title = "CHI TIẾT HỒ SƠ NHÂN VIÊN", Subtitle = $"{employee.Id} - {employee.FullName}"
        };

        Text = $"Chi tiết nhân viên {employee.Id}";
        Name = "EmployeeDetails";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(780, 660);
        MinimumSize = new Size(600, 480);
        ShowInTaskbar = false;
        MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10f);

        bool inactive = !employee.IsActive
            || string.Equals(employee.Status?.Trim(), "Đã nghỉ việc", StringComparison.OrdinalIgnoreCase);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(16)
        };
        foreach (float height in new[] { 38f, 30f, 42f })
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        layout.Controls.Add(new Label
        {
            Text = "CHI TIẾT HỒ SƠ NHÂN VIÊN",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(44, 68, 92),
            Font = new Font(Font.FontFamily, 15f, FontStyle.Bold)
        }, 0, 0);

        layout.Controls.Add(new Label
        {
            Text = $"{employee.Id} · {employee.FullName}",
            Name = "EmployeeDetailsSummary",
            Dock = DockStyle.Fill,
            AutoEllipsis = true
        }, 0, 1);

        layout.Controls.Add(new Label
        {
            Text = $"Trạng thái: {Fallback(employee.Status, "Chưa cập nhật")}  |  Lương cơ bản hiện hành: {FormatAmount(employee.CurrentBaseSalary)}",
            Name = "EmployeeDetailsHighlight",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8),
            BackColor = inactive ? Color.FromArgb(253, 236, 234) : Color.FromArgb(226, 243, 237),
            ForeColor = inactive ? Color.FromArgb(166, 40, 40) : Color.FromArgb(17, 112, 81),
            Font = new Font(Font, FontStyle.Bold)
        }, 0, 2);

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Field",
            Width = 220,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Details",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        layout.Controls.Add(_grid, 0, 3);

        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var close_button = new Button { Text = "Đóng", DialogResult = DialogResult.Cancel, MinimumSize = new Size(95, 32), AutoSize = true };
        footer.Controls.Add(close_button);
        var export_button = new Button
        {
            Name = "ExportEmployeeDetailsPdf", Text = "Xuất PDF", MinimumSize = new Size(105, 32), AutoSize = true,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(44, 85, 119), ForeColor = Color.White,
            UseVisualStyleBackColor = false, Cursor = Cursors.Hand
        };
        export_button.FlatAppearance.BorderSize = 0;
        export_button.Click += (_, _) => RecordDetailsPdfExport.Save(this, _pdf_report, $"Employee_{_pdf_report.RecordId}.pdf");
        footer.Controls.Add(export_button);
        layout.Controls.Add(footer, 0, 4);
        AcceptButton = CancelButton = close_button;

        Controls.Add(layout);
        PopulateDetails(employee);
    }

    private void PopulateDetails(Employee employee)
    {
        Group("THÔNG TIN CÁ NHÂN");
        Row("Mã nhân viên", employee.Id);
        Row("Họ và tên", employee.FullName);
        Row("Họ (và tên đệm)", employee.LastName);
        Row("Tên", employee.FirstName);
        Row("Ngày sinh", employee.DateOfBirth == default ? null : employee.DateOfBirth.ToString("dd/MM/yyyy", Culture));
        Row("Giới tính", employee.Gender);
        Row("Bằng cấp / Trình độ", employee.Degree);

        Group("THÔNG TIN LIÊN HỆ");
        Row("Số điện thoại", employee.PhoneNumber);
        Row("Email", employee.Email);

        Group("THÔNG TIN CÔNG VIỆC & LƯƠNG");
        Row("Phòng ban", FormatRelation(employee.DepartmentId, employee.DepartmentName, "Chưa phân công"));
        Row("Chức vụ", FormatRelation(employee.PositionId, employee.PositionName, "Chưa gán chức vụ"));
        Row("Ngày vào làm", employee.HireDate == default ? null : employee.HireDate.ToString("dd/MM/yyyy", Culture));
        Row("Lương cơ bản hiện hành", FormatAmount(employee.CurrentBaseSalary));
        Row("Trạng thái làm việc", employee.Status);
        Row("Đang hoạt động", employee.IsActive ? "Có" : "Không");
    }

    private void Group(string title)
    {
        _report_section = new RecordDetailsSection { Title = title };
        _pdf_report.Sections.Add(_report_section);
        int index = _grid.Rows.Add(title, string.Empty);
        _grid.Rows[index].DefaultCellStyle.BackColor = Color.FromArgb(232, 239, 245);
        _grid.Rows[index].DefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
    }

    private void Row(string label, string? value)
    {
        string text = Fallback(value, "Chưa có thông tin");
        _grid.Rows.Add(label, text);
        _report_section!.Fields.Add(new RecordDetailsField(label, text));
    }

    private static string Fallback(string? value, string default_text)
    {
        return string.IsNullOrWhiteSpace(value) ? default_text : value.Trim();
    }

    private static string FormatAmount(decimal amount)
    {
        string pattern = amount == decimal.Truncate(amount) ? "N0" : "N2";
        return $"{amount.ToString(pattern, Culture)} đ";
    }

    private static string FormatRelation(string? id, string? name, string empty_text)
    {
        bool has_id = !string.IsNullOrWhiteSpace(id);
        bool has_name = !string.IsNullOrWhiteSpace(name);
        if (has_id && has_name) return $"{id!.Trim()} - {name!.Trim()}";
        if (has_name) return name!.Trim();
        if (has_id) return id!.Trim();
        return empty_text;
    }
}
