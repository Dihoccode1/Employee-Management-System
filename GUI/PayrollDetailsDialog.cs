using System.Globalization;
using BUS;
using DAO;

namespace GUI;

// Xem số liệu của bản ghi đã lưu, không tính lại hoặc thay đổi bảng lương.
internal sealed class PayrollDetailsDialog : Form
{
    private static readonly CultureInfo culture = CultureInfo.GetCultureInfo("vi-VN");
    private readonly PayrollDetailsReport report;

    public PayrollDetailsDialog(Payroll payroll_record, IReadOnlyList<SalaryComponentExplanation> sources)
    {
        report = new() { Payroll = payroll_record, Sources = sources };
        Text = $"Chi tiết bảng lương {payroll_record.Id} - {payroll_record.EmployeeName}";
        Name = "PayrollDetails";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1320, 780);
        MinimumSize = new Size(1000, 620);
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10f);
        BackColor = Color.White;

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1,
            Padding = new Padding(22, 18, 22, 14), Margin = Padding.Empty
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddItem(content, new Label
        {
            Text = "BẢNG LƯƠNG CHI TIẾT", AutoSize = true,
            Font = new Font(Font.FontFamily, 15f, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 68, 92), Margin = new Padding(0, 0, 0, 14)
        });
        AddItem(content, new Label
        {
            Text = "Mã chứng từ, dự án và lý do được ghi ngay cạnh từng khoản. Cuộn xuống để xem đầy đủ.",
            AutoSize = true, Margin = new Padding(0, 0, 0, 12), ForeColor = Color.FromArgb(44, 85, 119)
        });

        var information = CreateGrid(150);
        AddRow(information, "Nhân viên", payroll_record.EmployeeName, "EmployeeName");
        AddRow(information, "Mã nhân viên", payroll_record.EmployeeId, "EmployeeId");
        AddRow(information, "Mã bảng lương", payroll_record.Id, "MaBangLuong");
        AddRow(information, "Kỳ lương", $"Tháng {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} - Quý {payroll_record.SalaryQuarter}", "KyLuong");
        AddRow(information, "Chấm công tháng", payroll_record.MonthlyAttendanceId, "MonthlyAttendanceId");
        AddRow(information, "Ngày công", payroll_record.WorkDays.ToString("N2", culture), "WorkDays");
        AddRow(information, "Lương cơ bản", Amount(payroll_record.BaseSalary), "BaseSalary");
        AddRow(information, "Trạng thái", payroll_record.Status, "Status");
        if (payroll_record.Penalty > 0)
            AddRow(information, "Lý do phạt", string.IsNullOrWhiteSpace(payroll_record.PenaltyReason) ? "Chưa có lý do được lưu." : payroll_record.PenaltyReason, "PenaltyReason");
        AddItem(content, information);

        // Suy ra phần lương theo công từ các khoản đã lưu, không dùng công/lương hồ sơ mới.
        decimal rewards_and_allowances = payroll_record.HolidayBonus + payroll_record.ProjectBonus + payroll_record.PositionAllowance
            + payroll_record.SeniorityAllowance + payroll_record.ProjectAllowance;
        decimal total_income = payroll_record.NetSalary + payroll_record.Penalty;
        decimal attendance_salary = total_income - rewards_and_allowances;

        var component_source = sources.ToDictionary(k => k.Property);
        SalaryComponentExplanation? Source(string property) => component_source.GetValueOrDefault(property);
        var source_note = sources.FirstOrDefault()?.SourceNote ?? "Chưa có thông tin nguồn.";
        // Ghi chú nguồn dùng trong báo cáo xuất; từng khoản giữ thông tin đối chiếu.
        int warning_index = source_note.IndexOf(" Tổng nguồn", StringComparison.Ordinal);
        if (warning_index >= 0) source_note = source_note[..warning_index];
        report.SourceNote = source_note;
        var components = CreateSalaryComponentTable();
        components.Margin = new Padding(0, 16, 0, 12);
        DrawComponentRow(components, "KHOẢN LƯƠNG", "NỘI DUNG / LÝ DO", "SỐ TIỀN", bold: true, background: Color.FromArgb(233, 239, 244));
        var net_salary_source = Source(nameof(Payroll.NetSalary));
        string attendance_method = net_salary_source?.Rows.FirstOrDefault()?.ElementAtOrDefault(1)?.ToString()
            ?? "Phần lương theo công được suy ra từ các khoản đã lưu.";
        string attendance_comparison = $"Ngày công tính lương: {Number(payroll_record.WorkDays)} ngày (chưa có thông tin công chuẩn).";
        if (Source(nameof(Payroll.WorkDays))?.Rows.FirstOrDefault()?.ElementAtOrDefault(1) is decimal standard_work_days && standard_work_days > 0)
        {
            attendance_comparison = $"Ngày công tính lương: {Number(payroll_record.WorkDays)} / {Number(standard_work_days)} ngày chuẩn";
            attendance_method = $"{Amount(payroll_record.BaseSalary)} × {Number(payroll_record.WorkDays)} / {Number(standard_work_days)} ngày công chuẩn";
        }
        AddComponent(components, "Lương theo ngày công", $"{attendance_comparison}{Environment.NewLine}Chấm công: {payroll_record.MonthlyAttendanceId}{Environment.NewLine}Lương cơ bản: {Amount(payroll_record.BaseSalary)}{Environment.NewLine}Cách tính: {attendance_method}", attendance_salary, "LuongTheoNgayCong");
        AddComponent(components, "Thưởng lễ/Tết và khác", SourceDescription(Source(nameof(Payroll.HolidayBonus))), payroll_record.HolidayBonus, "HolidayBonus");
        AddComponent(components, "Thưởng dự án", SourceDescription(Source(nameof(Payroll.ProjectBonus))), payroll_record.ProjectBonus, "ProjectBonus");
        AddComponent(components, "Phụ cấp chức vụ", SourceDescription(Source(nameof(Payroll.PositionAllowance))), payroll_record.PositionAllowance, "PositionAllowance");
        AddComponent(components, "Phụ cấp thâm niên", SourceDescription(Source(nameof(Payroll.SeniorityAllowance))), payroll_record.SeniorityAllowance, "SeniorityAllowance");
        AddComponent(components, "Phụ cấp dự án", SourceDescription(Source(nameof(Payroll.ProjectAllowance))), payroll_record.ProjectAllowance, "ProjectAllowance");
        AddComponent(components, "Tổng thu nhập", $"Lương theo công: {Amount(attendance_salary)}{Environment.NewLine}Thưởng và phụ cấp: +{Amount(rewards_and_allowances)}", total_income, "TongThuNhap", bold: true);
        string penalty_reason = payroll_record.Penalty == 0 ? "Kỳ này không có tiền phạt."
            : $"Bảng lương: {payroll_record.Id}{Environment.NewLine}Lý do: " + (string.IsNullOrWhiteSpace(payroll_record.PenaltyReason)
                ? "Chưa có lý do phạt được lưu. Cần bổ sung lý do thực tế ở màn hình Sửa bảng lương." : payroll_record.PenaltyReason);
        var penalty_rule = payroll_record.SourceDetails?.PenaltyRule ?? payroll_record.PenaltyRule;
        if (penalty_rule is not null)
            penalty_reason = $"Quy định: {penalty_rule.Id} — {penalty_rule.Name}{Environment.NewLine}"
                + $"Mức theo quy định: {Amount(penalty_rule.PenaltyAmount)}{Environment.NewLine}" + penalty_reason;
        AddComponent(components, "Tiền phạt (trừ)", penalty_reason, payroll_record.Penalty, "Penalty");
        AddItem(content, components);

        var net_salary_value = CreateSalaryComponentTable();
        net_salary_value.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);
        AddComponent(net_salary_value, "LƯƠNG THỰC NHẬN", $"{Amount(total_income)} − {Amount(payroll_record.Penalty)}", payroll_record.NetSalary, "NetSalary",
            bold: true, background: Color.FromArgb(226, 242, 235));
        net_salary_value.ForeColor = Color.FromArgb(17, 112, 81);
        AddItem(content, net_salary_value);

        var scroll_area = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        scroll_area.Controls.Add(content);
        var tabs = new TabControl { Name = "CacTabChiTietLuong", Dock = DockStyle.Fill };
        var overview = new TabPage("Tổng quan") { Name = "TongQuan", BackColor = Color.White };
        overview.Controls.Add(scroll_area);
        tabs.TabPages.Add(overview);
        tabs.TabPages.Add(CreateSourceTab(payroll_record, sources));
        var row = new Button
        {
            Text = "Đóng", Name = "DongChiTiet", DialogResult = DialogResult.Cancel,
            AutoSize = true, MinimumSize = new Size(100, 34), Margin = new Padding(4)
        };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(14, 6, 14, 6), BackColor = Color.FromArgb(245, 247, 249)
        };
        buttons.Controls.Add(row);
        foreach (bool is_pdf in new[] { false, true })
        {
            var button = new Button
            {
                Text = is_pdf ? "Xuất PDF" : "Xuất Excel", Name = is_pdf ? "ExportPdf" : "ExportExcel",
                AutoSize = true, MinimumSize = new Size(115, 34), Margin = new Padding(4)
            };
            button.Click += (_, _) => ExportReport(is_pdf);
            buttons.Controls.Add(button);
        }
        AcceptButton = CancelButton = row;
        Controls.Add(tabs);
        Controls.Add(buttons);
    }

    private void ExportReport(bool is_pdf)
    {
        var payroll_record = report.Payroll;
        using var dialog = new SaveFileDialog
        {
            Title = is_pdf ? "Xuất bảng lương ra PDF" : "Xuất bảng lương ra Excel",
            Filter = is_pdf ? "PDF (*.pdf)|*.pdf" : "Excel (*.xlsx)|*.xlsx",
            DefaultExt = is_pdf ? "pdf" : "xlsx", AddExtension = true,
            FileName = $"BangLuong_{payroll_record.Id}_{payroll_record.EmployeeId}_{payroll_record.SalaryYear}_{payroll_record.SalaryMonth:00}"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            UseWaitCursor = true;
            var export = new PayrollDetailsExportBUS();
            if (is_pdf) export.ExportPdf(dialog.FileName, report);
            else export.ExportExcel(dialog.FileName, report);
            MessageBox.Show(this, $"Đã xuất bảng lương {payroll_record.Id}.\n{dialog.FileName}", "Xuất bảng lương",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Không thể xuất bảng lương", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { UseWaitCursor = false; }
    }

    private TabPage CreateSourceTab(Payroll payroll_record, IReadOnlyList<SalaryComponentExplanation> sources)
    {
        var tab = new TabPage("Nguồn từng khoản") { Name = "NguonTungKhoan", BackColor = Color.White, Padding = new Padding(12) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 295));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var label = new Label
        {
            Text = $"{payroll_record.EmployeeName} | {payroll_record.Id} | Kỳ {payroll_record.SalaryMonth:00}/{payroll_record.SalaryYear} — Chọn khoản bên trái để xem nguồn.",
            Name = "NhanNguonBangLuong", Dock = DockStyle.Fill, Padding = new Padding(4)
        };
        layout.Controls.Add(label, 0, 0);
        layout.SetColumnSpan(label, 2);
        var selection = new ListBox
        {
            Name = "ChonKhoanLuong", Dock = DockStyle.Fill, IntegralHeight = false,
            DisplayMember = nameof(SalaryComponentExplanation.Title), DataSource = sources.ToList(),
            BackColor = Color.FromArgb(240, 245, 249), HorizontalScrollbar = true
        };
        var detail = new Panel { Name = "NoiDungNguonKhoan", Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };
        void ShowSource()
        {
            foreach (Control old in detail.Controls.Cast<Control>().ToArray()) old.Dispose();
            if (selection.SelectedItem is not SalaryComponentExplanation source) return;
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
            panel.Controls.Add(new Label
            {
                Name = "TieuDeNguonKhoan", Text = $"{source.Title}\nSố đã lưu: {source.SavedAmount.ToString("N2", culture)} {source.Unit}",
                Dock = DockStyle.Fill, ForeColor = Color.FromArgb(44, 68, 92), Font = new Font(Font, FontStyle.Bold)
            }, 0, 0);
            panel.Controls.Add(new Label { Text = source.Explanation, Dock = DockStyle.Fill, Padding = new Padding(4) }, 0, 1);
            panel.Controls.Add(SalaryExplanationDialog.CreateVoucherTable(source), 0, 2);
            bool needs_comparison = !source.HasSavedSource || source.SourceTotal is decimal total && total != source.SavedAmount;
            panel.Controls.Add(new TextBox
            {
                Name = "DoiChieuNguon", Text = SalaryExplanationDialog.Compare(source),
                Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0), ReadOnly = true, Multiline = true,
                ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, TabStop = false,
                ForeColor = needs_comparison ? Color.FromArgb(139, 83, 0) : Color.FromArgb(17, 112, 81),
                BackColor = needs_comparison ? Color.FromArgb(255, 248, 229) : Color.FromArgb(232, 246, 237)
            }, 0, 3);
            detail.Controls.Add(panel);
        }
        selection.SelectedIndexChanged += (_, _) => ShowSource();
        layout.Controls.Add(selection, 0, 1);
        layout.Controls.Add(detail, 1, 1);
        tab.Controls.Add(layout);
        ShowSource();
        return tab;
    }

    private static string Number(decimal value) => value.ToString(value == decimal.Truncate(value) ? "N0" : "N2", culture);
    private static string Amount(decimal value) => Number(value) + " đ";

    private static string SourceDescription(SalaryComponentExplanation? source)
    {
        if (source is null) return "Chưa có thông tin nguồn của khoản này.";
        string JoinValues(object? value) => value switch
        {
            null => "",
            DateTime date => date == default ? "Chưa ghi ngày" : date.ToString("dd/MM/yyyy"),
            decimal number => Number(number),
            _ => value.ToString() ?? ""
        };
        var rows = source.Rows.Select(row =>
        {
            object? Value(string column)
            {
                int index = source.Columns.IndexOf(column);
                return index < 0 ? null : row.ElementAtOrDefault(index);
            }
            string Text(string column) => JoinValues(Value(column));
            string Join(params string[] text_value) => string.Join(" — ", text_value.Where(c => !string.IsNullOrWhiteSpace(c)));
            string AmountColumn(string column) => Value(column) is decimal number ? Amount(number) : Text(column);
            var text_rows = new List<string>();
            void Add(string label, string text_value)
            {
                if (!string.IsNullOrWhiteSpace(text_value)) text_rows.Add($"{label}: {text_value}");
            }
            bool has_project = !string.IsNullOrWhiteSpace(Text("Mã dự án"));
            switch (source.Property)
            {
                case nameof(Payroll.HolidayBonus):
                case nameof(Payroll.ProjectBonus):
                    if (has_project) Add("Dự án", Join(Text("Mã dự án"), Text("Dự án")));
                    Add(Text("Quy định thưởng") is { Length: > 0 } reward_name ? reward_name : "Tiền thưởng", AmountColumn("Số tiền (đ)"));
                    Add("Chứng từ", Text("Mã thưởng") + (Text("Mã quy định").Length > 0 ? $" (quy định {Text("Mã quy định")})" : ""));
                    Add("Ngày thưởng", Text("Ngày thưởng"));
                    Add("Lý do", Text("Lý do"));
                    break;
                case nameof(Payroll.SeniorityAllowance):
                case nameof(Payroll.ProjectAllowance):
                    if (has_project) Add("Dự án", Join(Text("Mã dự án"), Text("Dự án")));
                    Add(Text("Quy định phụ cấp") is { Length: > 0 } allowance_name ? allowance_name : "Phụ cấp", AmountColumn("Số tiền (đ)"));
                    Add("Chứng từ", Text("Mã phụ cấp") + (Text("Mã quy định").Length > 0 ? $" (quy định {Text("Mã quy định")})" : ""));
                    Add("Áp dụng", Text("Đến ngày").Length > 0 ? $"{Text("Từ ngày")} → {Text("Đến ngày")}" : $"Từ {Text("Từ ngày")}");
                    Add("Lý do", Text("Lý do"));
                    break;
                case nameof(Payroll.PositionAllowance):
                    Add("Chức vụ", Join(Text("Mã chức vụ"), Text("Chức vụ")));
                    Add("Mức theo chức vụ", AmountColumn("Mức theo chức vụ (đ)"));
                    if (Value("Mức theo chức vụ (đ)") is decimal item && Value("Số tiền đã lưu (đ)") is decimal saved && item != saved)
                        Add("Mức áp dụng", Amount(saved));
                    Add("Ghi chú", Text("Lý do / ghi chú"));
                    break;
                default:
                    for (int column = 0; column < source.Columns.Count; column++) Add(source.Columns[column], JoinValues(row.ElementAtOrDefault(column)));
                    break;
            }
            return string.Join(Environment.NewLine, text_rows);
        });
        string description = string.Join(Environment.NewLine + Environment.NewLine, rows);
        if (description.Length == 0) description = source.SavedAmount == 0
            ? "Không có chứng từ phát sinh khoản này trong kỳ."
            : "Chưa tìm thấy chứng từ nguồn phù hợp với số tiền đã lưu.";
        if (source.SourceTotal is decimal total && total != source.SavedAmount)
            description += $"{Environment.NewLine}Lưu ý: tổng chứng từ nguồn {Number(total)} {source.Unit} khác số đã lưu. Dữ liệu nguồn có thể đã thay đổi.";
        return description;
    }

    private static TableLayoutPanel CreateSalaryComponentTable()
    {
        var grid = new TableLayoutPanel
        {
            Name = "BangKhoanLuongTongQuan", Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3,
            Margin = Padding.Empty, GrowStyle = TableLayoutPanelGrowStyle.AddRows
        };
        foreach (float empty in new[] { 21f, 61f, 18f })
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, empty));
        // Giới hạn chiều ngang để mã, tên dự án và lý do dài tự xuống dòng.
        grid.SizeChanged += (_, _) =>
        {
            foreach (Control o in grid.Controls)
            {
                int column = grid.GetColumn(o);
                o.MaximumSize = new Size(Math.Max(1, (int)(grid.ClientSize.Width * grid.ColumnStyles[column].Width / 100)), 0);
            }
        };
        return grid;
    }

    private void AddComponent(TableLayoutPanel grid, string label, string source, decimal amount,
        string name = "", bool bold = false, Color? background = null)
    {
        report.Components.Add(new(label, source, amount, bold));
        DrawComponentRow(grid, label, source, Amount(amount), name, bold, background);
    }

    private static void DrawComponentRow(TableLayoutPanel grid, string label, string source, string amount,
        string name = "", bool bold = false, Color? background = null)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var text_value = new[] { label, source, amount };
        for (int column = 0; column < text_value.Length; column++)
        {
            var o = new Label
            {
                Text = text_value[column], AutoSize = true, Dock = DockStyle.Fill,
                Name = name.Length == 0 ? "" : column == 1 ? "Source" + name : column == 2 ? name : "Label" + name,
                Padding = new Padding(8, 8, 8, 8), Margin = Padding.Empty,
                BackColor = background ?? (row % 2 == 0 ? Color.FromArgb(246, 249, 251) : Color.White),
                TextAlign = column == 2 ? ContentAlignment.TopRight : ContentAlignment.TopLeft
            };
            if (bold || column == 0) o.Font = new Font(grid.Font, FontStyle.Bold);
            grid.Controls.Add(o, column, row);
        }
    }

    private static TableLayoutPanel CreateGrid(int? label_width = null)
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2,
            Margin = Padding.Empty, GrowStyle = TableLayoutPanelGrowStyle.AddRows
        };
        grid.ColumnStyles.Add(label_width.HasValue
            ? new ColumnStyle(SizeType.Absolute, label_width.Value)
            : new ColumnStyle(SizeType.Percent, 60));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, label_width.HasValue ? 100 : 40));
        return grid;
    }

    private static void AddItem(TableLayoutPanel content, Control item)
    {
        int row = content.RowCount++;
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        item.Dock = DockStyle.Top;
        content.Controls.Add(item, 0, row);
    }

    private static void AddRow(TableLayoutPanel grid, string label, string value,
        string name = "", bool bold = false, Color? background = null)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        foreach (var (text_value, column) in new[] { (label, 0), (value, 1) })
        {
            var o = new Label
            {
                Text = text_value, AutoSize = true, Dock = DockStyle.Fill,
                Name = column == 1 ? name : "", Padding = new Padding(8, 6, 8, 6),
                Margin = Padding.Empty, BackColor = background ?? Color.White,
                TextAlign = column == 1 && grid.ColumnStyles[0].SizeType == SizeType.Percent
                    ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft
            };
            if (bold) o.Font = new Font(grid.Font, FontStyle.Bold);
            grid.Controls.Add(o, column, row);
        }
    }
}
