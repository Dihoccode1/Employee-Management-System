using BUS;

namespace GUI;

internal sealed class SalaryInformationForm : Form
{
    private readonly TabControl _tabs = new()
    {
        Dock = DockStyle.Fill,
        // Giữ một hàng, có nút cuộn khi cửa sổ hẹp; tránh đổi hàng tab làm lặp bố cục WinForms.
        Multiline = false,
        DrawMode = TabDrawMode.OwnerDrawFixed,
        Padding = new Point(12, 6),
        HotTrack = true
    };

    public SalaryInformationForm(string connection_string, EmployeeBUS employee_service)
    {
        Text = "Thông tin lương";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(1100, 740);
        MinimumSize = new Size(720, 460);
        Font = new Font("Segoe UI", 9.5f);

        AddTab("Chấm công ngày", () => new AttendanceForm(
            ServiceFactory.CreateAttendanceService(connection_string),
            ServiceFactory.CreateAttendanceStatusService(connection_string), employee_service,
            ServiceFactory.CreateSystemParameterService(connection_string)));
        AddTab("Chấm công tháng", () => new MonthlyAttendanceForm(ServiceFactory.CreateMonthlyAttendanceService(connection_string), employee_service));
        AddTab("Bảng lương", () => new PayrollForm(ServiceFactory.CreatePayrollService(connection_string)));
        AddTab("Phụ cấp nhân viên", () => new EmployeeAllowanceForm(ServiceFactory.CreateEmployeeSeniorityAllowanceService(connection_string), employee_service));
        AddTab("Khen thưởng nhân viên", () => new EmployeeRewardForm(ServiceFactory.CreateEmployeeRewardService(connection_string), employee_service));
        AddTab("Trạng thái chấm công", () => new AttendanceStatusForm(
            ServiceFactory.CreateAttendanceStatusService(connection_string)));
        AddTab("Quy định phụ cấp", () => new SeniorityAllowanceRuleForm(ServiceFactory.CreateSeniorityAllowanceRuleService(connection_string)));
        AddTab("Quy định thưởng", () => new RewardRuleForm(ServiceFactory.CreateRewardRuleService(connection_string)));
        AddTab("Quy định phạt", () => new PenaltyRuleForm(ServiceFactory.CreatePenaltyRuleService(connection_string)));
        AddTab("Thông tin phạt", () => new PenaltyInfoForm(ServiceFactory.CreatePenaltyInfoService(connection_string)));
        Controls.Add(_tabs);
        _tabs.SelectedIndex = 2;
        _tabs.DrawItem += DrawTab;
        _tabs.SelectedIndexChanged += (_, _) =>
        {
            _tabs.Invalidate();
            ShowSelectedTab();
        };
        Shown += (_, _) => ShowSelectedTab();
    }

    private void DrawTab(object? sender, DrawItemEventArgs args)
    {
        bool selected = args.Index == _tabs.SelectedIndex;
        Color background_color = selected ? Color.FromArgb(22, 128, 96) : Color.FromArgb(44, 85, 119);
        using var brush = new SolidBrush(background_color);
        args.Graphics.FillRectangle(brush, args.Bounds);
        TextRenderer.DrawText(args.Graphics, _tabs.TabPages[args.Index].Text, _tabs.Font,
            args.Bounds, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if ((args.State & DrawItemState.Focus) != 0)
            ControlPaint.DrawFocusRectangle(args.Graphics, Rectangle.Inflate(args.Bounds, -3, -3), Color.White, background_color);
    }

    private void AddTab(string label, Func<Form> create_form)
    {
        _tabs.TabPages.Add(new TabPage(label) { Tag = create_form, Padding = Padding.Empty });
    }

    private void ShowSelectedTab()
    {
        if (_tabs.SelectedTab is not TabPage page || page.Controls.Count > 0 || page.Tag is not Func<Form> create_form)
            return;

        // Chỉ tải khi mở tab lần đầu; giữ nội dung đang nhập khi chuyển qua lại.
        Form form = create_form();
        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
        form.Dock = DockStyle.Fill;
        form.MinimumSize = Size.Empty;
        page.Controls.Add(form);
        form.Show();
    }
}
