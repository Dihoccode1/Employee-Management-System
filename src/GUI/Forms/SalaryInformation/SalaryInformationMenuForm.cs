using BUS;
using BUS.HumanResources.Employees;
using GUI.Forms.SalaryInformation.Attendance;
using GUI.Forms.SalaryInformation.EmployeeRewards;
using GUI.Forms.SalaryInformation.EmployeeSeniorityAllowances;
using GUI.Forms.SalaryInformation.MonthlyAttendance;
using GUI.Forms.SalaryInformation.Payroll;
using GUI.Forms.SalaryInformation.RewardRules;
using GUI.Forms.SalaryInformation.SeniorityAllowanceRules;

namespace GUI.Forms.SalaryInformation;

// Mở các màn hình chấm công, phụ cấp, thưởng và lương từ MainForm.cs.
internal sealed class SalaryInformationMenuForm : Form
{
    // TƯ DUY: Nhận cấu hình và service nhân viên để mở các chức năng lương.
    public SalaryInformationMenuForm(string connection_string, EmployeeService employee_service)
    {
        // Bước 1: Tạo menu và gắn cách mở từng màn hình theo cấu hình đã truyền.
        var service = ServiceFactory.CreateSalaryInformationService(connection_string);
        Text = "Thông tin lương";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 380);
        MinimumSize = new Size(620, 360);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, Padding = new Padding(16) };
        for (int column = 0; column < 3; column++)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        for (int row = 0; row < 3; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));

        AddItem(layout, "Chấm công ngày", () => new AttendanceForm(
            ServiceFactory.CreateAttendanceService(connection_string), employee_service,
            ServiceFactory.CreateSystemParameterService(connection_string)));
        AddItem(layout, "Chấm công tháng", () => new MonthlyAttendanceForm(service, employee_service));
        AddItem(layout, "Bảng lương", () => new PayrollForm(service));
        AddItem(layout, "Quy định phụ cấp", () => new SeniorityAllowanceRuleForm(service));
        AddItem(layout, "Phụ cấp nhân viên", () => new EmployeeSeniorityAllowanceForm(service, employee_service));
        AddItem(layout, "Quy định thưởng", () => new RewardRuleForm(service));
        AddItem(layout, "Khen thưởng nhân viên", () => new EmployeeRewardForm(service, employee_service));
        Controls.Add(layout);
    }

    // TƯ DUY: Nhận nội dung cùng thao tác và thêm nút vào giao diện.
    private void AddItem(TableLayoutPanel layout, string label, Func<Form> create_form)
    {
        // Bước 1: Gắn sự kiện để thao tác chạy khi người dùng bấm.
        var button = new Button { Text = label, Dock = DockStyle.Fill, Margin = new Padding(6) };
        button.Click += (_, _) =>
        {
            using var form = create_form();
            form.ShowDialog(this);
        };
        int index = layout.Controls.Count;
        layout.Controls.Add(button, index % 3, index / 3);
    }
}
