using BUS;
using DAO;

namespace GUI;

// GUI nhận bộ lọc và hiển thị kết quả từ BUS; không truy vấn SQL hoặc cộng tiền tại đây.
public sealed partial class ProjectStatisticsForm : Form
{
    private readonly StatisticsBUS _statistics_service;
    private readonly ProjectPdfReportBUS _pdf_service;
    private readonly ProjectStatisticsExcelBUS _excel_service = ServiceFactory.CreateProjectStatisticsExcelService();
    private CancellationTokenSource? _lifetime = new();
    // Giữ token ngay khi tạo form; không truy cập Source.Token sau khi source đã Dispose.
    private readonly CancellationToken _lifetime_token;
    private StatisticsDashboard? _current_dashboard;
    private bool _loading;
    private string _filter_report = "";
    private readonly TableLayoutPanel _specific_filters = new() { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, Margin = Padding.Empty };
    private readonly ComboBox _department_filter = CreateCombo(), _employee_filter = CreateCombo(),
        _manager_filter = CreateCombo(), _position_filter = CreateCombo(), _state_filter = CreateCombo(), _flag_filter = CreateCombo();
    private readonly TextBox _amount_from = new() { Dock = DockStyle.Fill, PlaceholderText = "Từ" },
        _amount_to = new() { Dock = DockStyle.Fill, PlaceholderText = "Đến" };
    private readonly ComboBox _report_box = CreateCombo();
    private readonly Button _day_button = CreateButton("Tính theo ngày");
    private readonly ComboBox _interval_box = CreateCombo();
    private readonly ComboBox _group_box = CreateCombo();
    private readonly ComboBox _pie_metric_box = CreateCombo();
    private readonly NumericUpDown _year_box = new() { Minimum = 1900, Maximum = 2200, Dock = DockStyle.Fill };
    private readonly DateTimePicker _from_box = CreateDate();
    private readonly DateTimePicker _to_box = CreateDate();
    private readonly Panel _filter_panel = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _grid = CreateGrid();
    private readonly Label _budget_total = CreateTotal(Color.FromArgb(20, 110, 75));
    private readonly Label _allowance_total = CreateTotal(Color.FromArgb(35, 100, 175));
    private readonly Label _bonus_total = CreateTotal(Color.FromArgb(135, 65, 150));
    private readonly Label _status = new() { Dock = DockStyle.Fill, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly StatisticsChart _bar_chart = new(false);
    private readonly StatisticsChart _pie_chart = new(true);
    private readonly Button _excel_button = CreateButton("Xuất Excel");
    private readonly Button _pdf_button = CreateButton("Xuất PDF");
    private readonly Button _details_button = CreateButton("Chi tiết");

    public ProjectStatisticsForm(StatisticsBUS statistics_service, ProjectPdfReportBUS pdf_service)
    {
        _lifetime_token = _lifetime.Token;
        _statistics_service = statistics_service;
        _pdf_service = pdf_service;
        Text = "Thống kê tổng hợp";
        ClientSize = new Size(1180, 800);
        MinimumSize = new Size(760, 560);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.FromArgb(242, 245, 249);
        InitializeFilters();
        BuildLayout();
        TableColumnLayout.Apply(this);
        SetExportEnabled(false);
        Shown += async (_, _) => await LoadStatisticsAsync();
        FormClosing += (_, _) => _lifetime?.Cancel();
    }

    private void InitializeFilters()
    {
        _report_box.DisplayMember = nameof(StatisticsReportDefinition.Title);
        _report_box.ValueMember = nameof(StatisticsReportDefinition.Key);
        _report_box.DataSource = StatisticsBUS.Reports.ToList();
        UpdateIntervalOptions();
        BindOptions(_group_box, [new("DEPARTMENT", "Phòng ban"), new("MANAGER", "Người quản lý")]);
        BindOptions(_pie_metric_box, [new("0", "Tỷ trọng ngân sách"), new("1", "Tỷ trọng phụ cấp"), new("2", "Tỷ trọng thưởng")]);
        _year_box.Value = DateTime.Today.Year;
        ResetDateRange();
        _year_box.ValueChanged += (_, _) => ResetDateRange();
        _pie_metric_box.SelectedIndexChanged += (_, _) => _pie_chart.SetMetric(Math.Max(0, _pie_metric_box.SelectedIndex));
        _report_box.SelectedIndexChanged += async (_, _) =>
        {
            UpdateIntervalOptions();
            if (IsHandleCreated && Visible) await LoadStatisticsAsync();
        };
        _excel_button.Click += (_, _) => ExportExcel();
        _pdf_button.Click += (_, _) =>
        {
            if (_current_dashboard is null) return;
            if (_current_dashboard.ProjectSummary is { } summary)
            {
                using var preview = new ProjectReportPreviewDialog(summary, _pdf_service);
                preview.ShowDialog(this);
            }
            else
            {
                using var preview = new StatisticsReportDialog(_current_dashboard, _pdf_service);
                preview.ShowDialog(this);
            }
        };
        _details_button.Click += (_, _) => ShowDetails();
    }

    private void UpdateIntervalOptions()
    {
        string selected = _interval_box.SelectedValue?.ToString() ?? "QUARTER";
        string report_type = _report_box.SelectedValue?.ToString() ?? "PROJECT";
        var definition = StatisticsBUS.GetDefinition(report_type);
        var options = new List<Option> { new("QUARTER", "Theo quý"), new("MONTH", "Theo tháng"), new("YEAR", "Theo năm") };
        if (!definition.Monthly) options.Add(new("DAY", "Theo ngày"));
        BindOptions(_interval_box, options);
        _interval_box.SelectedValue = definition.Monthly && selected == "DAY" ? "MONTH" : selected;
        _interval_box.Enabled = !definition.ByDepartment;
        _day_button.Enabled = !definition.Monthly && !definition.ByDepartment;
        _group_box.Enabled = report_type == "PROJECT";
    }

    private void ResetDateRange()
    {
        int year = (int)_year_box.Value;
        _from_box.Value = new DateTime(year, 1, 1);
        _to_box.Value = year == DateTime.Today.Year ? DateTime.Today : new DateTime(year, 12, 31);
    }

    private void BuildLayout()
    {
        var origin = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 4), ColumnCount = 1, RowCount = 4 };
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 306));
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        origin.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        origin.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4, Padding = new Padding(4) };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        filters.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        AddFilter(filters, "Loại thống kê:", _report_box, 0, 0);
        var period_controls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        period_controls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        period_controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50));
        period_controls.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        period_controls.Controls.Add(_interval_box, 0, 0);
        period_controls.Controls.Add(new Label { Text = "Năm:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 1, 0);
        period_controls.Controls.Add(_year_box, 2, 0);
        AddFilter(filters, "Kỳ:", period_controls, 2, 0);
        AddFilter(filters, "Từ ngày:", _from_box, 0, 1);
        AddFilter(filters, "Đến ngày:", _to_box, 2, 1);
        _specific_filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _specific_filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        _specific_filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        _specific_filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        for (int row = 0; row < 3; row++) _specific_filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        filters.Controls.Add(_specific_filters, 0, 2);
        filters.SetColumnSpan(_specific_filters, 4);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 2, 0, 0), Margin = Padding.Empty };
        var update_button = CreateButton("Cập nhật bảng");
        update_button.BackColor = Color.FromArgb(17, 126, 96);
        update_button.ForeColor = Color.White;
        update_button.FlatAppearance.BorderSize = 0;
        update_button.Click += async (_, _) => await LoadStatisticsAsync();
        _day_button.Click += async (_, _) => { _interval_box.SelectedValue = "DAY"; await LoadStatisticsAsync(); };
        actions.Controls.AddRange([update_button, _day_button, _excel_button, _pdf_button, _details_button]);
        var clear_button = CreateButton("Xóa bộ lọc");
        clear_button.Click += async (_, _) => { _filter_report = ""; await LoadStatisticsAsync(); };
        actions.Controls.Add(clear_button);
        actions.Controls.Add(new Label { Text = "Nhóm:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
        _group_box.Dock = DockStyle.None;
        _group_box.Width = 135;
        actions.Controls.Add(_group_box);
        filters.Controls.Add(actions, 0, 3);
        filters.SetColumnSpan(actions, 4);
        _filter_panel.Controls.Add(filters);
        var filter_root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        filter_root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        filter_root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        filter_root.Controls.Add(_filter_panel, 0, 0);
        var totals = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(10, 0, 6, 0) };
        for (int index = 0; index < 3; index++) totals.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        totals.Controls.Add(_budget_total, 0, 0);
        totals.Controls.Add(_allowance_total, 1, 0);
        totals.Controls.Add(_bonus_total, 2, 0);
        filter_root.Controls.Add(totals, 0, 1);
        origin.Controls.Add(Wrap("Điều kiện lọc · Báo cáo tổng hợp", filter_root), 0, 0);
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(StatisticsDashboardRow.Label), HeaderText = "Kỳ" });
        foreach (var (property, title) in new[] { ("First", "Ngân sách (đ)"), ("Second", "Phụ cấp (đ)"), ("Third", "Thưởng (đ)") })
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                HeaderText = title,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
        origin.Controls.Add(Wrap("Bảng thống kê", _grid), 0, 1);
        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.Controls.Add(Wrap("Biểu đồ cột", _bar_chart), 0, 0);
        var pie_panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        pie_panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        pie_panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pie_panel.Controls.Add(_pie_metric_box, 0, 0);
        pie_panel.Controls.Add(_pie_chart, 0, 1);
        charts.Controls.Add(Wrap("Biểu đồ tròn", pie_panel), 1, 0);
        origin.Controls.Add(charts, 0, 2);
        origin.Controls.Add(_status, 0, 3);
        Controls.Add(origin);
    }

    private async Task LoadStatisticsAsync()
    {
        if (_loading || IsDisposed || Disposing || _lifetime_token.IsCancellationRequested) return;
        _loading = true;
        _filter_panel.Enabled = false;
        _pie_metric_box.Enabled = false;
        SetExportEnabled(false);
        UseWaitCursor = true;
        _status.Text = "Đang đọc số liệu từ database…";
        try
        {
            string report_type = _report_box.SelectedValue?.ToString() ?? "PROJECT";
            if (_filter_report != report_type)
                BuildSpecificFilters(report_type, await _statistics_service.GetFilterOptionsAsync(report_type, _lifetime_token));
            var filter = new ProjectStatisticsDashboardFilter
            {
                Interval = _interval_box.SelectedValue?.ToString() ?? "QUARTER",
                Year = (int)_year_box.Value,
                FromDate = _from_box.Value.Date,
                ToDate = _to_box.Value.Date,
                BudgetGroupBy = _group_box.SelectedValue?.ToString() ?? "DEPARTMENT",
                DepartmentId = Selected(_department_filter),
                EmployeeId = report_type is "PAYROLL" or "PAYROLL_DEPARTMENT" or "ATTENDANCE" ? Selected(_employee_filter) : "",
                ManagerId = report_type == "PROJECT" ? Selected(_manager_filter) : "",
                PositionId = report_type == "EMPLOYEES" ? Selected(_position_filter) : "",
                Status = report_type is "PROJECT" or "PAYROLL" or "PAYROLL_DEPARTMENT" ? Selected(_state_filter) : "",
                IsActive = report_type == "EMPLOYEES" ? Flag() : null,
                HasPenalty = report_type is "PAYROLL" or "PAYROLL_DEPARTMENT" ? Flag() : null,
                HasOvertime = report_type == "ATTENDANCE" ? Flag() : null,
                AmountFrom = report_type != "EMPLOYEES" ? Amount(_amount_from) : null,
                AmountTo = report_type != "EMPLOYEES" ? Amount(_amount_to) : null
            };
            var dashboard = await _statistics_service.GetDashboardAsync(report_type, filter, _lifetime_token);
            if (IsDisposed || Disposing || _lifetime_token.IsCancellationRequested) return;
            _current_dashboard = dashboard;
            _grid.Columns[0].HeaderText = dashboard.GroupHeader;
            for (int index = 0; index < 3; index++)
            {
                _grid.Columns[index + 1].HeaderText = $"{dashboard.Columns[index]} ({dashboard.Unit})";
                _grid.Columns[index + 1].DefaultCellStyle.Format = dashboard.NumberFormat;
            }
            _grid.DataSource = dashboard.Rows;
            SetTotals(_budget_total, 0, dashboard);
            SetTotals(_allowance_total, 1, dashboard);
            SetTotals(_bonus_total, 2, dashboard);
            BindOptions(_pie_metric_box, dashboard.Columns.Select((title, index) => new Option(index.ToString(), $"Tỷ trọng {title.ToLower()}")).ToList());
            _bar_chart.SetData(dashboard);
            _pie_chart.SetData(dashboard);
            _status.Text = $"{dashboard.Rows.Count:N0} nhóm · {dashboard.SourceCount:N0} bản ghi · {dashboard.DateBasis}";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing || _lifetime_token.IsCancellationRequested) return;
            _status.Text = "Chưa cập nhật được số liệu. Bảng và tệp xuất vẫn dùng lần tải thành công gần nhất.";
            MessageBox.Show(this, ex.Message, "Thống kê tổng hợp", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _loading = false;
            if (!IsDisposed && !Disposing && !_lifetime_token.IsCancellationRequested)
            {
                UseWaitCursor = false;
                _filter_panel.Enabled = true;
                _pie_metric_box.Enabled = true;
                SetExportEnabled(_current_dashboard is not null);
            }
        }
    }

    private void ExportExcel()
    {
        if (_current_dashboard is null) return;
        using var dialog = new SaveFileDialog { Filter = "Excel 97–2003 (*.xls)|*.xls", FileName = $"ThongKe_{_current_dashboard.ReportType}_{_current_dashboard.FromDate:yyyyMMdd}_{_current_dashboard.ToDate:yyyyMMdd}.xls" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _excel_service.ExportToXls(dialog.FileName, _current_dashboard);
            MessageBox.Show(this, "Đã xuất bảng thống kê ra Excel.", "Xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Không thể xuất Excel", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    // Giữ ba bảng chi tiết: ngân sách theo nhóm, phụ cấp và thưởng theo dự án.
    private void ShowDetails()
    {
        if (_current_dashboard is null) return;
        if (_current_dashboard.ProjectSummary is not { } summary)
        {
            using var report = new StatisticsReportDialog(_current_dashboard, _pdf_service);
            report.ShowDialog(this);
            return;
        }
        using var dialog = new Form { Text = $"Chi tiết thống kê · {summary.PeriodTitle}", Size = new Size(1050, 620), MinimumSize = new Size(700, 420), StartPosition = FormStartPosition.CenterParent, Font = Font };
        var tabs = new TabControl { Dock = DockStyle.Fill };
        foreach (var (title, rows, total, criterion) in new[]
        {
            ("Ngân sách", summary.BudgetRows, summary.TotalBudget, summary.BudgetCriterionTitle),
            ("Phụ cấp", summary.AllowanceRows, summary.TotalAllowance, "Dự án"),
            ("Thưởng", summary.BonusRows, summary.TotalBonus, "Dự án")
        })
        {
            var page = new TabPage(title);
            var grid = CreateGrid();
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "GroupName", HeaderText = criterion });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ItemCount", HeaderText = title == "Ngân sách" ? "Số dự án" : "Số chi tiết" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Amount", HeaderText = "Số tiền (đ)", DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight } });
            grid.DataSource = rows;
            page.Controls.Add(grid);
            page.Controls.Add(new Label { Text = $"Tổng {title.ToLower()}: {total:N0} đ", Dock = DockStyle.Bottom, Height = 32, Padding = new Padding(8), ForeColor = Color.FromArgb(17, 126, 96) });
            tabs.TabPages.Add(page);
        }
        dialog.Controls.Add(tabs);
        TableColumnLayout.Apply(dialog);
        dialog.ShowDialog(this);
    }

    private void SetExportEnabled(bool enabled) => _excel_button.Enabled = _pdf_button.Enabled = _details_button.Enabled = enabled;
    private static void SetTotals(Label label, int index, StatisticsDashboard dashboard) =>
        label.Text = $"{dashboard.Columns[index]}\nNăm {dashboard.Year}: {dashboard.YearTotals[index].ToString(dashboard.NumberFormat)} {dashboard.Unit}\n" +
            $"Kỳ lọc: {dashboard.RangeTotals[index].ToString(dashboard.NumberFormat)} {dashboard.Unit}";
    private static void AddFilter(TableLayoutPanel panel, string title, Control control, int column, int row)
    {
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, column, row);
        panel.Controls.Add(control, column + 1, row);
    }
    private static ComboBox CreateCombo() => new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private static DateTimePicker CreateDate() => new() { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", MinDate = new DateTime(1900, 1, 1), MaxDate = new DateTime(2200, 12, 31) };
    private static Button CreateButton(string title) => new() { Text = title, AutoSize = true, Height = 32, MinimumSize = new Size(95, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.White, Margin = new Padding(0, 0, 8, 0) };
    private static Label CreateTotal(Color color) => new() { Dock = DockStyle.Fill, ForeColor = color, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private static GroupBox Wrap(string title, Control child)
    {
        var group = new GroupBox { Text = title, Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.White, Margin = new Padding(0, 0, 6, 8) };
        group.Controls.Add(child);
        return group;
    }
    private static DataGridView CreateGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AutoGenerateColumns = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        RowHeadersWidth = 24,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 30,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(232, 242, 247), ForeColor = Color.FromArgb(32, 58, 75) },
        AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 250, 252) }
    };
    private static void BindOptions(ComboBox box, List<Option> options)
    {
        box.DisplayMember = nameof(Option.Label);
        box.ValueMember = nameof(Option.Value);
        box.DataSource = options;
    }
    private sealed record Option(string Value, string Label);
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Close và Dispose có thể được gọi liên tiếp; chỉ nhận quyền dọn source đúng một lần.
            var lifetime = Interlocked.Exchange(ref _lifetime, null);
            if (lifetime is not null)
            {
                try { lifetime.Cancel(); }
                finally { lifetime.Dispose(); }
            }
        }
        base.Dispose(disposing);
    }
}
