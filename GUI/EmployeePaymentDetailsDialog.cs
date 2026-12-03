using System.Globalization;
using DAO;

namespace GUI;

internal sealed class EmployeePaymentDetailsDialog : Form
{
    private static readonly CultureInfo culture=CultureInfo.GetCultureInfo("vi-VN");
    private readonly DataGridView grid=new()
    {
        Name="PaymentDetailsContent",Dock=DockStyle.Fill,ReadOnly=true,RowHeadersVisible=false,ColumnHeadersVisible=false,
        AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToOrderColumns=false,
        AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
        SelectionMode=DataGridViewSelectionMode.CellSelect,MultiSelect=false,
        ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableWithoutHeaderText,
        DefaultCellStyle=new DataGridViewCellStyle {WrapMode=DataGridViewTriState.True,Padding=new Padding(8),BackColor=Color.White},
        AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle {BackColor=Color.FromArgb(246,249,251)}
    };

    public EmployeePaymentDetailsDialog(EmployeeAllowance item,SeniorityAllowanceRule? rule)
        : this("Chi tiết phụ cấp",item.Id,item.EmployeeName,item.AllowanceAmount)
    {
        Group("THÔNG TIN PHỤ CẤP");
        Row("Mã phụ cấp",item.Id);
        Employee(item.EmployeeId,item.EmployeeName);
        Row("Loại khoản",item.ProjectId is null ? "Phụ cấp theo quy định (không gắn dự án)" : "Phụ cấp dự án");
        Project(item.ProjectId,item.ProjectName);
        Row("Từ ngày",item.StartDate.ToString("dd/MM/yyyy"));
        Row("Đến ngày",item.EndDate?.ToString("dd/MM/yyyy") ?? "Chưa xác định ngày kết thúc");
        Row("Trạng thái chi trả",item.PaymentStatus);
        Row("Lý do phụ cấp",item.Reason);
        Group("QUY ĐỊNH PHỤ CẤP HIỆN HÀNH");
        Row("Mã quy định",item.AllowanceRuleId);
        Row("Tên quy định",rule?.Name ?? item.RuleName);
        if(rule is not null)
        {
            Row("Mức theo quy định",Amount(rule.AllowanceAmount));
            Row("Ngày công tối thiểu",rule.MinimumWorkDays.ToString("0.##",culture)+" ngày");
            Row("Điều kiện hưởng",rule.EligibilityCondition);
            Row("Mô tả quy định",rule.Description);
        }
        else Row("Thông tin quy định","Chưa có chi tiết quy định trong danh sách đã tải.");
    }

    public EmployeePaymentDetailsDialog(EmployeeReward item,RewardRule? rule)
        : this("Chi tiết khen thưởng",item.Id,item.EmployeeName,item.RewardAmount)
    {
        Group("THÔNG TIN KHEN THƯỞNG");
        Row("Mã khen thưởng",item.Id);
        Employee(item.EmployeeId,item.EmployeeName);
        Row("Loại khoản",item.ProjectId is null ? "Thưởng theo quy định (không gắn dự án)" : "Thưởng dự án");
        Project(item.ProjectId,item.ProjectName);
        Row("Ngày thưởng",item.RewardDate.ToString("dd/MM/yyyy"));
        Row("Trạng thái chi trả",item.PaymentStatus);
        Row("Lý do khen thưởng",item.Reason);
        Group("QUY ĐỊNH THƯỞNG HIỆN HÀNH");
        Row("Mã quy định",item.RewardRuleId);
        Row("Tên quy định",rule?.Name ?? item.RuleName);
        if(rule is not null)
        {
            Row("Mức theo quy định",Amount(rule.RewardAmount));
            Row("Ngày công tối thiểu",rule.MinimumWorkDays.ToString("0.##",culture)+" ngày");
            Row("Ngày hiệu lực",rule.EffectiveDate.ToString("dd/MM/yyyy"));
            Row("Điều kiện thưởng",rule.RewardCondition);
            Row("Mô tả quy định",rule.Description);
        }
        else Row("Thông tin quy định","Chưa có chi tiết quy định trong danh sách đã tải.");
    }

    private EmployeePaymentDetailsDialog(string title,string id,string emp,decimal amount)
    {
        Text=$"{title} {id}";Name="EmployeePaymentDetails";
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(900,700);MinimumSize=new Size(680,500);
        ShowInTaskbar=false;MinimizeBox=false;BackColor=Color.White;Font=new Font("Segoe UI",10f);
        var layout=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(16)};
        foreach(float height in new[] {38f,30f,42f})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,46));
        layout.Controls.Add(new Label {Text=title.ToUpper(culture),Dock=DockStyle.Fill,ForeColor=Color.FromArgb(44,68,92),Font=new Font(Font.FontFamily,15f,FontStyle.Bold)},0,0);
        layout.Controls.Add(new Label {Text=$"{id} · {emp}",Name="PaymentEmployee",Dock=DockStyle.Fill,AutoEllipsis=true},0,1);
        layout.Controls.Add(new Label {Text="Số tiền đã ghi nhận: "+Amount(amount),Name="PaymentAmount",Dock=DockStyle.Fill,
            TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8),BackColor=Color.FromArgb(226,243,237),ForeColor=Color.FromArgb(17,112,81),Font=new Font(Font,FontStyle.Bold)},0,2);
        grid.Columns.Add(new DataGridViewTextBoxColumn {Name="Content",Width=220,SortMode=DataGridViewColumnSortMode.NotSortable});
        grid.Columns.Add(new DataGridViewTextBoxColumn {Name="Details",AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill,SortMode=DataGridViewColumnSortMode.NotSortable});
        layout.Controls.Add(grid,0,3);
        var close_button=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
        var row=new Button {Text="Đóng",DialogResult=DialogResult.Cancel,MinimumSize=new Size(95,32),AutoSize=true};
        close_button.Controls.Add(row);layout.Controls.Add(close_button,0,4);AcceptButton=CancelButton=row;
        Controls.Add(layout);
    }

    private static string Amount(decimal number)=>number.ToString("N2",culture)+" đ";
    private void Row(string label,string? value)=>grid.Rows.Add(label,string.IsNullOrWhiteSpace(value)?"Chưa có thông tin":value);
    private void Group(string name)
    {
        int index=grid.Rows.Add(name,"");
        grid.Rows[index].DefaultCellStyle.BackColor=Color.FromArgb(232,239,245);
        grid.Rows[index].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
    }
    private void Employee(string id,string name)
    {
        Row("Mã nhân viên",id);
        Row("Họ tên",name.StartsWith(id+" - ",StringComparison.OrdinalIgnoreCase)?name[(id.Length+3)..]:name);
    }
    private void Project(string? id,string name)
    {
        Row("Mã dự án",string.IsNullOrWhiteSpace(id)?"Không gắn dự án":id);
        if(!string.IsNullOrWhiteSpace(id))Row("Tên dự án",name);
    }
}
