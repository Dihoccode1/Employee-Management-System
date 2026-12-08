using BUS;
using DAO;

namespace GUI;

internal sealed class CompanyPayrollDeleteDialog : Form
{
    private readonly CompanyPayrollBUS _service;
    private readonly ComboBox _month=new() {Name="DeletePayrollMonth",DropDownStyle=ComboBoxStyle.DropDownList,Width=110};
    private readonly NumericUpDown _year=new() {Name="DeletePayrollYear",Minimum=1753,Maximum=9999,Width=95};
    private readonly Button _open=new() {Name="LoadDeletePayrollPeriod",Text="Mở bảng lương",AutoSize=true};
    private readonly Button _delete=new() {Name="DeleteCompanyPayrollPeriod",Text="Xóa bảng lương công ty",AutoSize=true};
    private readonly Label _summary=new() {Name="DeletePayrollSummary",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    private readonly Label _result=new() {Name="DeletePayrollResult",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    private readonly DataGridView _grid=new() {Name="DeletePayrollGrid",Dock=DockStyle.Fill,ReadOnly=true,AutoGenerateColumns=false,
        AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,
        SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White};
    private readonly Label _empty=new() {Name="DeletePayrollEmptyMessage",TextAlign=ContentAlignment.MiddleCenter,BackColor=Color.White,
        ForeColor=Color.FromArgb(85,100,115),Font=new Font("Segoe UI",12f)};
    private List<Payroll> _records=[];
    private bool _busy;
    private int _loaded_month,_loaded_year;
    public bool Deleted {get;private set;}
    private bool PeriodLoaded=>_loaded_month==_month.SelectedIndex+1 && _loaded_year==(int)_year.Value;

    public CompanyPayrollDeleteDialog(CompanyPayrollBUS service,int month,int year)
    {
        _service=service;Name="CompanyPayrollDelete";Text="Xóa bảng lương toàn công ty";
        Font=new Font("Segoe UI",9.5f);ClientSize=new Size(1250,700);MinimumSize=new Size(850,480);ShowInTaskbar=false;
        _month.Items.AddRange(Enumerable.Range(1,12).Select(value=>(object)$"Tháng {value}").ToArray());
        _month.SelectedIndex=month-1;_year.Value=year;
        var layout=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new Padding(12)};
        foreach(int height in new[] {48,42,34,38})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,50));
        layout.Controls.Add(new Label {Text="Xóa bảng lương toàn công ty theo kỳ",Dock=DockStyle.Fill,
            Font=new Font(Font.FontFamily,16f,FontStyle.Bold),ForeColor=Color.FromArgb(44,68,92)},0,0);
        var period=new FlowLayoutPanel {Dock=DockStyle.Fill,WrapContents=false};
        period.Controls.AddRange([new Label {Text="Tháng:",AutoSize=true,Margin=new Padding(0,7,8,0)},_month,
            new Label {Text="Năm:",AutoSize=true,Margin=new Padding(12,7,8,0)},_year,_open]);
        layout.Controls.Add(period,0,1);layout.Controls.Add(_summary,0,2);layout.Controls.Add(_result,0,3);
        void Column(string property,string caption,string? format=null,int minimum=75)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn {DataPropertyName=property,HeaderText=caption,MinimumWidth=minimum,
                FillWeight=property==nameof(Payroll.EmployeeName)?200:100,
                DefaultCellStyle=new DataGridViewCellStyle {Format=format,Alignment=format is null?DataGridViewContentAlignment.MiddleLeft:DataGridViewContentAlignment.MiddleRight}});
        }
        Column(nameof(Payroll.Id),"Mã",minimum:65);Column(nameof(Payroll.EmployeeName),"Nhân viên",minimum:175);
        Column(nameof(Payroll.SalaryMonth),"Tháng",minimum:55);Column(nameof(Payroll.SalaryYear),"Năm",minimum:60);
        Column(nameof(Payroll.WorkDays),"Ngày công","N2");Column(nameof(Payroll.BaseSalary),"Lương cơ bản","N2",100);
        Column(nameof(Payroll.HolidayBonus),"Thưởng lễ/Tết","N2");Column(nameof(Payroll.ProjectBonus),"Thưởng dự án","N2");
        Column(nameof(Payroll.SeniorityAllowance),"PC thâm niên","N2");Column(nameof(Payroll.ProjectAllowance),"PC dự án","N2");
        Column(nameof(Payroll.PositionAllowance),"PC chức vụ","N2");Column(nameof(Payroll.Penalty),"Tiền phạt","N2");
        Column(nameof(Payroll.NetSalary),"Thực nhận","N2",110);Column(nameof(Payroll.Status),"Trạng thái",minimum:100);
        _grid.Controls.Add(_empty);layout.Controls.Add(_grid,0,4);
        var close=new Button {Name="CloseDeleteCompanyPayroll",Text="Quay lại",AutoSize=true};
        var actions=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,8,0,0)};
        _delete.BackColor=Color.FromArgb(164,57,57);_delete.ForeColor=Color.White;_delete.FlatStyle=FlatStyle.Flat;
        actions.Controls.AddRange([close,_delete]);layout.Controls.Add(actions,0,5);Controls.Add(layout);
        _month.SelectedIndexChanged+=(_,_)=>PeriodChanged();_year.ValueChanged+=(_,_)=>PeriodChanged();
        _open.Click+=async (_,_)=>await LoadPeriodAsync();_delete.Click+=async (_,_)=>await DeletePeriodAsync();
        close.Click+=(_,_)=>Close();_grid.SizeChanged+=(_,_)=>PositionEmptyMessage();
        _grid.DataBindingComplete+=(_,_)=>PositionEmptyMessage();
        Shown+=async (_,_)=>await LoadPeriodAsync();FormClosing+=(_,e)=>e.Cancel=_busy;
        PeriodChanged();
    }

    private void PeriodChanged()
    {
        _loaded_month=_loaded_year=0;_records=[];_grid.DataSource=_records;
        _summary.Text="Chọn tháng/năm và bấm Mở bảng lương để xem toàn bộ kỳ sẽ xóa.";
        _result.Text="";_empty.Text="Chưa mở bảng lương của kỳ đã chọn.";UpdateActions();
    }
    private void UpdateActions()
    {
        _month.Enabled=_year.Enabled=_open.Enabled=_grid.Enabled=!_busy;UseWaitCursor=_busy;
        _delete.Enabled=!_busy && PeriodLoaded && _records.Count>0;
        _delete.Text=PeriodLoaded?$"Xóa bảng lương tháng {_loaded_month:00}/{_loaded_year}":"Xóa bảng lương công ty";
        PositionEmptyMessage();
    }
    private void PositionEmptyMessage()
    {
        _empty.Visible=_grid.Rows.Count==0;
        int scrollbar=_grid.Controls.OfType<HScrollBar>().FirstOrDefault(bar=>bar.Visible)?.Height??0;
        _empty.SetBounds(1,_grid.ColumnHeadersHeight+1,Math.Max(0,_grid.ClientSize.Width-2),
            Math.Max(0,_grid.ClientSize.Height-_grid.ColumnHeadersHeight-scrollbar-2));_empty.BringToFront();
    }
    private void BindPeriod(List<Payroll> records,int month,int year)
    {
        _records=records;_loaded_month=month;_loaded_year=year;_grid.DataSource=records;
        _summary.Text=$"Kỳ {month:00}/{year} | {records.Count} bảng lương | Tổng thực nhận: {records.Sum(item=>item.NetSalary):N0} đ";
        _result.Text="Xóa toàn bộ kỳ được chọn, không chỉ dòng nhân viên đang chọn. Công tháng, phụ cấp và khen thưởng vẫn giữ.";
        _empty.Text=$"Hiện chưa có bảng lương tháng {month:00}/{year}.";UpdateActions();
    }
    private async Task LoadPeriodAsync()
    {
        if(_busy)return;
        int month=_month.SelectedIndex+1,year=(int)_year.Value;
        _busy=true;_empty.Text="Đang tải bảng lương...";UpdateActions();
        try
        {
            var records=await _service.GetPeriodAsync(month,year);
            if(!IsDisposed)BindPeriod(records,month,year);
        }
        catch(Exception error)
        {
            if(!IsDisposed){PeriodChanged();MessageBox.Show(this,error.Message,"Chưa tải được bảng lương",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
        finally{_busy=false;if(!IsDisposed)UpdateActions();}
    }
    private async Task DeletePeriodAsync()
    {
        if(_busy || !PeriodLoaded || _records.Count==0)return;
        int month=_loaded_month,year=_loaded_year;
        var records=_records.ToList();
        if(MessageBox.Show(this,$"Xóa toàn bộ bảng lương công ty tháng {month:00}/{year}?\n\n"
            +$"Số lượng: {records.Count} bảng lương.\nTổng thực nhận: {records.Sum(item=>item.NetSalary):N0} đ.\n\n"
            +"Chấm công, nhân viên, phụ cấp và khen thưởng vẫn được giữ.","Xác nhận xóa cả kỳ lương",
            MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        _busy=true;UpdateActions();
        try
        {
            int deleted=await _service.DeletePeriodAsync(month,year,records);
            Deleted=true;
            if(!IsDisposed)
            {
                BindPeriod([],month,year);
                _result.Text=$"Đã xóa {deleted} bảng lương của tháng {month:00}/{year}. Có thể tính lại kỳ này từ dữ liệu công tháng.";
            }
        }
        catch(Exception error)
        {
            if(!IsDisposed){PeriodChanged();MessageBox.Show(this,error.Message,"Chưa xóa được bảng lương",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
        finally{_busy=false;if(!IsDisposed)UpdateActions();}
    }
}
