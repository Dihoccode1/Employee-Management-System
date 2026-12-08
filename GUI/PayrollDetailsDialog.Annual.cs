using BUS;
using DAO;

namespace GUI;

internal sealed partial class PayrollDetailsDialog
{
    private TabPage CreateAnnualTab(PayrollDetailsReport year_report,CompanyPayrollRow? company_row=null)
    {
        var annual=year_report.AnnualSummary!;
        var tab=new TabPage(annual.Quarter is null?"Theo năm":"Theo quý") {Name=annual.Quarter is null?"TheoNam":"TheoQuy",BackColor=Color.White};
        var content=new TableLayoutPanel {Name="AnnualPayrollContent",Dock=DockStyle.Top,AutoSize=true,ColumnCount=1,
            Padding=new Padding(22,18,22,14),Margin=Padding.Empty};
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        AddItem(content,new Label {Text=$"BẢNG LƯƠNG {annual.PeriodLabel.ToUpperInvariant()}",Name="AnnualPayrollTitle",AutoSize=true,
            Font=new Font(Font.FontFamily,15f,FontStyle.Bold),ForeColor=Color.FromArgb(44,68,92),Margin=new Padding(0,0,0,14)});
        AddItem(content,new Label {Text=year_report.SourceNote,Name="AnnualPayrollCoverage",AutoSize=true,
            MaximumSize=new Size(1100,0),ForeColor=Color.FromArgb(44,85,119),Margin=new Padding(0,0,0,12)});
        var info=CreateGrid(175);
        AddRow(info,"Nhân viên",annual.EmployeeName,"AnnualEmployeeName");
        AddRow(info,"Mã nhân viên",annual.EmployeeId,"AnnualEmployeeId");
        AddRow(info,"Năm tổng hợp",annual.Year.ToString(),"AnnualPayrollYear");
        if(annual.Quarter is int quarter) AddRow(info,"Quý tổng hợp",quarter.ToString(),"QuarterlyPayrollQuarter");
        if(company_row is not null)
        {
            AddRow(info,"Dự án tham gia",string.IsNullOrWhiteSpace(company_row.Projects)?$"Không có dự án được ghi nhận trong {annual.PeriodUnit}.":company_row.Projects.Replace("; ",Environment.NewLine),"AnnualPayrollProjects");
            AddRow(info,"Ghi chú",company_row.Note,"AnnualPayrollNote");
        }
        AddRow(info,"Số tháng đã có lương",$"{annual.MonthCount} / {annual.ExpectedMonthCount} tháng","AnnualMonthCount");
        AddRow(info,"Tổng ngày công",Number(annual.WorkDays),"AnnualWorkDays");
        var missing=Enumerable.Range(annual.FirstMonth,annual.ExpectedMonthCount).Except(annual.MonthlyPayrolls.Select(p=>p.SalaryMonth)).ToArray();
        AddRow(info,"Tháng chưa có lương",missing.Length==0?$"Đã có đủ {annual.ExpectedMonthCount} tháng":string.Join(", ",missing.Select(m=>m.ToString("00"))),"AnnualMissingMonths");
        AddItem(content,info);
        AddItem(content,new Label {Text="CHI TIẾT TỪNG THÁNG",AutoSize=true,Font=new Font(Font,FontStyle.Bold),Margin=new Padding(0,16,0,8)});
        foreach(int selectedQuarter in annual.Quarter is int selected?[selected]:new[]{1,2,3,4})
        {
            int first=(selectedQuarter-1)*3+1;
            AddItem(content,new Label {Text=$"QUÝ {selectedQuarter} · THÁNG {first:00} – {first+2:00}",AutoSize=true,
                ForeColor=Color.FromArgb(36,58,79),Font=new Font(Font,FontStyle.Bold),Margin=new Padding(0,14,0,8)});
            AddItem(content,CreateAnnualMonthlyBreakdown(annual,selectedQuarter));
        }
        var totals=CreateGrid();totals.Name="AnnualPayrollTotals";totals.Margin=new Padding(0,16,0,0);
        AddRow(totals,$"Tổng thu nhập {annual.PeriodUnit}",Amount(annual.TotalIncome),"AnnualIncome",true);
        AddRow(totals,$"Tổng tiền phạt {annual.PeriodUnit}",Amount(annual.Penalty),"AnnualPenalty",true);
        AddRow(totals,$"LƯƠNG THỰC NHẬN {annual.PeriodUnit.ToUpperInvariant()}",Amount(annual.NetSalary),"AnnualNetSalary",true,Color.FromArgb(226,242,235));
        AddRow(totals,"Đã chi trả",Amount(annual.PaidAmount),"AnnualPaidAmount");
        AddRow(totals,"Chờ/chưa chi trả",Amount(annual.PendingAmount),"AnnualPendingAmount");
        if(annual.OtherStatusAmount!=0)AddRow(totals,"Trạng thái khác",Amount(annual.OtherStatusAmount),"AnnualOtherStatusAmount");
        AddItem(content,totals);
        var scroll=new Panel {Dock=DockStyle.Fill,AutoScroll=true};scroll.Controls.Add(content);tab.Controls.Add(scroll);
        return tab;
    }

    private DataGridView CreateAnnualMonthlyBreakdown(AnnualPayrollSummary annual,int quarter)
    {
        var months=Enumerable.Range((quarter-1)*3+1,3).Select(month=>annual.MonthlyPayrolls.FirstOrDefault(p=>p.SalaryMonth==month)).ToArray();
        var grid=new DataGridView
        {
            Name=$"AnnualMonthlyBreakdownQuarter{quarter}",Height=510,Dock=DockStyle.Top,ScrollBars=ScrollBars.None,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
            RowHeadersVisible=false,MultiSelect=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
            AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            DefaultCellStyle=new DataGridViewCellStyle {Padding=new Padding(8),WrapMode=DataGridViewTriState.True},
            AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle {BackColor=Color.FromArgb(246,249,251)},
            ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle {Padding=new Padding(8),WrapMode=DataGridViewTriState.True,BackColor=Color.FromArgb(233,239,244)},
            EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.CellSelect
        };
        grid.Columns.Add(new DataGridViewTextBoxColumn {Name="Component",HeaderText="KHOẢN LƯƠNG",FillWeight=28,MinimumWidth=60,SortMode=DataGridViewColumnSortMode.NotSortable});
        for(int index=0;index<3;index++)
        {
            int month=(quarter-1)*3+index+1;var p=months[index];
            grid.Columns.Add(new DataGridViewTextBoxColumn {Name=$"Month{month:00}",HeaderText=$"Tháng {month:00}/{annual.Year}\n{p?.Id??"Chưa có bảng lương"}",
                MinimumWidth=40,FillWeight=24,SortMode=DataGridViewColumnSortMode.NotSortable,DefaultCellStyle=new DataGridViewCellStyle {Alignment=DataGridViewContentAlignment.MiddleRight}});
        }
        void Row(string label,IEnumerable<object?> values,bool money=false,bool total=false)
        {
            int index=grid.Rows.Add(new object[] {label}.Concat(values.Select(value=>value??"—")).ToArray());var row=grid.Rows[index];row.Tag=money;
            row.MinimumHeight=32;
            if(total)row.DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
            if(label=="LƯƠNG THỰC NHẬN")row.DefaultCellStyle.BackColor=Color.FromArgb(226,242,235);
        }
        Row("Ngày công",months.Select(p=>(object?)p?.WorkDays));
        Row("Lương cơ bản tháng",months.Select(p=>(object?)p?.BaseSalary),true);
        var by_month=months.Select(p=>p is null?null:AnnualPayrollBUS.MonthlyComponents(p)).ToArray();
        var template=AnnualPayrollBUS.MonthlyComponents(annual.MonthlyPayrolls.First());
        for(int i=0;i<template.Count;i++)
        {
            int row_index=i;
            Row(template[i].ComponentName,by_month.Select(rows=>rows is null?null:(object?)rows[row_index].Amount),true,template[i].IsTotal);
        }
        Row("Trạng thái",months.Select(p=>(object?)p?.Status));
        grid.CellFormatting+=(_,e)=>
        {
            if(e.ColumnIndex>0&&e.RowIndex>=0&&e.Value is decimal value)
            {e.Value=grid.Rows[e.RowIndex].Tag is true?Amount(value):Number(value);e.FormattingApplied=true;}
        };
        bool fitting=false;
        void FitHeight()
        {
            if(fitting || grid.IsDisposed)return;
            fitting=true;
            try
            {
            int height=grid.ColumnHeadersHeight+grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible)+2;
            // Ngăn TableLayoutPanel ép chiều cao và che mất các dòng cuối.
            grid.MinimumSize=new Size(0,height);
            if(grid.Height!=height)grid.Height=height;
            }
            finally{fitting=false;}
        }
        grid.SizeChanged+=(_,_)=>FitHeight();
        grid.RowHeightChanged+=(_,_)=>FitHeight();
        grid.ColumnHeadersHeightChanged+=(_,_)=>FitHeight();FitHeight();
        grid.VisibleChanged+=(_,_)=>{if(grid.Visible)FitHeight();};
        return grid;
    }
}
