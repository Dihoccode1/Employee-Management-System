using DAO;

namespace GUI;

// Dòng thiếu công vẫn xem được nguyên nhân, không tạo bảng lương giả có tiền bằng 0.
internal sealed class CompanyPayrollRowInfoDialog : Form
{
    public CompanyPayrollRowInfoDialog(CompanyPayrollRow row)
    {
        Name="CompanyPayrollRowInfo";
        Text=$"Chi tiết bảng lương — {row.EmployeeName}";
        StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(850,430);
        MinimumSize=new Size(640,360);
        Font=new Font("Segoe UI",10);
        BackColor=Color.White;
        ShowInTaskbar=false;
        MinimizeBox=false;
        var content=new TableLayoutPanel {Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Padding=new Padding(20)};
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,160));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        void Field(string label,string value,string name="")
        {
            int index=content.RowCount++;
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.Controls.Add(new Label {Text=label,AutoSize=true,Dock=DockStyle.Fill,Padding=new Padding(6)},0,index);
            content.Controls.Add(new Label {Name=name,Text=value,AutoSize=true,Dock=DockStyle.Fill,
                Padding=new Padding(6),MaximumSize=new Size(600,0)},1,index);
        }
        Field("Nhân viên",row.EmployeeName);
        if(!row.IsSummary) Field("Mã bảng lương",row.Id.Length==0?"Chưa lưu":row.Id+" (mã tạm, chưa lưu)","PayrollPreviewId");
        Field("Kỳ lương",row.SummaryQuarter is int quarter?$"Quý {quarter}/{row.SalaryYear}":row.IsAnnual?$"Năm {row.SalaryYear}":$"{row.SalaryMonth:00}/{row.SalaryYear}");
        if(!row.IsAnnual)Field("Quý",row.SalaryQuarter.ToString(),"PayrollQuarterDetails");
        Field("Dự án tham gia",string.IsNullOrWhiteSpace(row.Projects)?"Không có dự án tham gia được ghi nhận trong kỳ này.":row.Projects.Replace("; ",Environment.NewLine),"PayrollProjectsDetails");
        Field("Ghi chú",row.Note,"PayrollNoteDetails");
        Field("Trạng thái",row.Status);
        content.SizeChanged+=(_,_)=>
        {
            foreach(Control field in content.Controls)
                if(field.Name is "PayrollProjectsDetails" or "PayrollNoteDetails")
                    field.MaximumSize=new Size(Math.Max(120,content.ClientSize.Width-200),0);
        };
        var scroll=new Panel {Dock=DockStyle.Fill,AutoScroll=true};
        scroll.Controls.Add(content);
        var close=new Button {Text="Đóng",DialogResult=DialogResult.Cancel,Dock=DockStyle.Right,Width=110};
        var footer=new Panel {Dock=DockStyle.Bottom,Height=54,Padding=new Padding(12)};
        footer.Controls.Add(close);
        Controls.Add(scroll);Controls.Add(footer);
        AcceptButton=CancelButton=close;
    }
}
