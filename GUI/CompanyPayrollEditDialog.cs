using System.Data;
using BUS;
using DAO;

namespace GUI;

internal sealed class CompanyPayrollEditDialog : Form
{
    private readonly BangLuongBUS _service;
    private readonly NumericUpDown _month=new() {Minimum=1,Maximum=12,Width=60};
    private readonly NumericUpDown _year=new() {Minimum=1753,Maximum=9999,Width=85};
    private readonly DataGridView _grid=new() {Dock=DockStyle.Fill,AutoGenerateColumns=true,AllowUserToAddRows=false,
        AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
        BackgroundColor=SystemColors.Window,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
    private readonly Button _save=new() {Text="Lưu toàn bộ thay đổi",AutoSize=true};
    private readonly Button _load=new() {Text="Mở bảng lương",AutoSize=true};
    private readonly TextBox _search=new() {Name="SearchCompanyPayrollEdit",Dock=DockStyle.Fill,
        PlaceholderText="Nhập mã hoặc tên nhân viên; chọn gợi ý bên dưới...",
        AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.CustomSource};
    private readonly Button _reload=new() {Name="ReloadCompanyPayrollEdit",Text="Tải lại",Dock=DockStyle.Fill};
    private readonly Label _summary=new() {AutoSize=true,Margin=new Padding(12,7,0,0)};
    private readonly Panel _period=new() {Dock=DockStyle.Fill};
    private DataTable? _table;
    private List<Payroll> _originals=[];
    private Dictionary<string,decimal> _standard_days=new();
    private bool _busy;
    private int _loaded_month,_loaded_year;
    private bool _period_has_data;
    private bool CanEditPeriod=>_period_has_data && _loaded_month==(int)_month.Value && _loaded_year==(int)_year.Value;
    public bool Saved {get;private set;}
    public Payroll? SelectedPayroll=>_grid.CurrentRow?.DataBoundItem is DataRowView row
        ?_originals.FirstOrDefault(item=>item.Id==Convert.ToString(row["Mã"])):null;

    public CompanyPayrollEditDialog(BangLuongBUS service,int month,int year)
    {
        _service=service;_month.Value=month;_year.Value=year;
        Text="Sửa bảng lương toàn công ty";ClientSize=new Size(1250,680);MinimumSize=new Size(850,480);
        StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",9.5f);ShowInTaskbar=false;
        var layout=new TableLayoutPanel {Dock=DockStyle.Fill,RowCount=5,ColumnCount=1,Padding=new Padding(12)};
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
        var period=new FlowLayoutPanel {Dock=DockStyle.Fill};
        period.Controls.AddRange([new Label {Text="Tháng",AutoSize=true},_month,new Label {Text="Năm",AutoSize=true},_year,_load,_summary]);
        var searchRow=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=3};
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,85));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90));
        searchRow.Controls.Add(new Label {Text="Tìm nhanh:",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,0);
        searchRow.Controls.Add(_search,1,0);searchRow.Controls.Add(_reload,2,0);layout.Controls.Add(searchRow,0,0);
        _period.Controls.Add(period);layout.Controls.Add(_period,0,1);
        layout.Controls.Add(new Label {Dock=DockStyle.Fill,Text="Nhấp đúp nhân viên để sửa ngày công, các khoản tiền và trạng thái. Lương thực nhận tự tính theo các khoản đã nhập."},0,2);
        layout.Controls.Add(_grid,0,3);
        var actions=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,8,0,0)};
        actions.Controls.Add(_save);layout.Controls.Add(actions,0,4);Controls.Add(layout);
        _grid.DataError+=(_,e)=>{e.ThrowException=false;MessageBox.Show(this,"Nhập số tiền hợp lệ, không âm.","Dữ liệu chưa hợp lệ");};
        _grid.CellDoubleClick+=(_,args)=>
        {
            if(args.RowIndex>=0)EditEmployeePayroll(args.RowIndex);
        };
        _load.Click+=async (_,_)=>await LoadAsync();
        _reload.Click+=async (_,_)=>await LoadAsync();
        _search.TextChanged+=(_,_)=>ApplyQuickSearch();
        _save.Click+=async (_,_)=>await SaveAsync();
        _month.ValueChanged+=(_,_)=>PeriodChanged();
        _year.ValueChanged+=(_,_)=>PeriodChanged();
        Busy(false);
        Shown+=async (_,_)=>await LoadAsync();
        FormClosing+=(_,e)=>{if(_busy){e.Cancel=true;return;}if(HasChanges() && MessageBox.Show(this,"Đóng và bỏ các thay đổi chưa lưu?","Bảng lương",MessageBoxButtons.YesNo)!=DialogResult.Yes)e.Cancel=true;};
    }

    private bool HasChanges()
    {
        _grid.EndEdit();
        if(_table is not null)BindingContext?[_table]?.EndCurrentEdit();
        return _table?.GetChanges() is not null;
    }
    private void Busy(bool value)
    {
        _busy=value;_reload.Enabled=_period.Enabled=!value;
        _search.Enabled=_grid.Enabled=_save.Enabled=!value && CanEditPeriod;
        UseWaitCursor=value;
    }

    private void PeriodChanged()
    {
        Busy(_busy);
        if(!CanEditPeriod)_summary.Text="Bấm Mở bảng lương để kiểm tra dữ liệu của kỳ đã chọn.";
        else _summary.Text=$"Kỳ {_loaded_month:00}/{_loaded_year}: {_originals.Count} bảng lương";
    }

    private void ApplyQuickSearch()
    {
        if(_table is null || !_grid.EndEdit())return;
        BindingContext?[_table]?.EndCurrentEdit();
        string term=string.Concat(_search.Text.Trim().Select(character=>character switch
        {
            '\''=>"''",'['=>"[[]",']'=>"[]]",'%'=>"[%]",'*'=>"[*]",_=>character.ToString()
        }));
        _table.DefaultView.RowFilter=term.Length==0?"":$"[Nhân viên] LIKE '%{term}%' OR [Mã nhân viên] LIKE '%{term}%'";
    }

    private async Task LoadAsync()
    {
        if(_busy)return;
        if(HasChanges() && MessageBox.Show(this,"Mở kỳ khác và bỏ thay đổi chưa lưu?","Bảng lương",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        Busy(true);
        _period_has_data=false;
        try
        {
            int month=(int)_month.Value,year=(int)_year.Value;
            var all=await _service.LayDanhSachAsync();
            _originals=all.Where(p=>p.SalaryMonth==month && p.SalaryYear==year).OrderBy(p=>p.EmployeeId).ToList();
            var attendance=await _service.LayChamCongThangAsync();
            _standard_days=_originals.ToDictionary(p=>p.Id,p=>p.SourceDetails?.MonthlyAttendance?.StandardWorkDays
                ??attendance.FirstOrDefault(work=>work.Id==p.MonthlyAttendanceId)?.StandardWorkDays??0);
            var table=new DataTable();
            foreach(string name in new[]{"Mã","Nhân viên"})table.Columns.Add(name,typeof(string));
            foreach(string name in new[]{"Ngày công","Lương cơ bản","Thưởng lễ/Tết","Thưởng dự án","PC thâm niên","PC dự án","Phụ cấp chức vụ","Tiền phạt","Thực nhận"})table.Columns.Add(name,typeof(decimal));
            foreach(string name in new[]{"Trạng thái","Lý do phạt","Ghi chú PC chức vụ"})table.Columns.Add(name,typeof(string));
            table.Columns.Add("Mã nhân viên",typeof(string));
            table.Columns.Add("Tháng",typeof(int));table.Columns.Add("Năm",typeof(int));
            foreach(var p in _originals)table.Rows.Add(p.Id,p.EmployeeName,p.WorkDays,p.BaseSalary,p.HolidayBonus,p.ProjectBonus,p.SeniorityAllowance,p.ProjectAllowance,p.PositionAllowance,p.Penalty,p.NetSalary,p.Status,p.PenaltyReason,p.PositionAllowanceReason,p.EmployeeId,p.SalaryMonth,p.SalaryYear);
            table.AcceptChanges();_table=table;_grid.DataSource=table;
            table.ColumnChanged+=(_,args)=>
            {
                if(args.Column?.DataType!=typeof(decimal) || args.Column.ColumnName=="Thực nhận")return;
                var original=_originals.FirstOrDefault(p=>p.Id==Convert.ToString(args.Row["Mã"]));
                if(original is null)return;
                try {args.Row["Thực nhận"]=BangLuongBUS.CalculateEditedNetSalary(ReadAmounts(args.Row,original),_standard_days[original.Id]);}
                catch(InvalidOperationException){args.Row["Thực nhận"]=DBNull.Value;}
            };
            foreach(DataGridViewColumn column in _grid.Columns)
            {
                column.ReadOnly=column.Name is "Mã" or "Nhân viên" or "Mã nhân viên" or "Thực nhận" or "Tháng" or "Năm";
                column.DefaultCellStyle.BackColor=Color.White;
                if(column.ValueType==typeof(decimal))column.DefaultCellStyle.Format="N2";
                if(column.Name is "Mã nhân viên" or "Lý do phạt" or "Ghi chú PC chức vụ")column.Visible=false;
            }
            (string Column,string Header,int Weight)[] visibleColumns=[
                ("Mã","Mã",65),("Nhân viên","Nhân viên",195),("Tháng","Tháng",75),("Năm","Năm",65),
                ("Ngày công","Ngày công",105),("Lương cơ bản","Lương cơ bản",124),("Thưởng lễ/Tết","Thưởng lễ/Tết",125),
                ("Thưởng dự án","Thưởng dự án",125),("PC thâm niên","Phụ cấp thâm niên",130),("PC dự án","Phụ cấp dự án",150),
                ("Thực nhận","Lương thực nhận",145),("Phụ cấp chức vụ","Phụ cấp chức vụ",138),("Tiền phạt","Tiền phạt",95),("Trạng thái","Trạng thái",100)];
            for(int index=0;index<visibleColumns.Length;index++)
            {
                var (name,header,weight)=visibleColumns[index];
                if(_grid.Columns[name] is not DataGridViewColumn column)continue;
                column.HeaderText=header;column.DisplayIndex=index;column.FillWeight=weight;
            }
            var suggestions=new AutoCompleteStringCollection();
            suggestions.AddRange(_originals.SelectMany(p=>new[]{p.EmployeeId,p.EmployeeName}).Distinct().ToArray());
            _search.AutoCompleteCustomSource=suggestions;
            ApplyQuickSearch();
            _loaded_month=month;_loaded_year=year;_period_has_data=_originals.Count>0;
            _summary.Text=$"Kỳ {month:00}/{year}: {_originals.Count} bảng lương";
            if(!_period_has_data)
            {
                string message=all.Any(p=>p.SalaryYear==year)
                    ?$"Chưa có dữ liệu bảng lương tháng {month:00} năm {year}."
                    :$"Chưa có dữ liệu bảng lương năm {year} (tháng {month:00}).";
                _summary.Text=message;
                MessageBox.Show(this,message,"Chưa có dữ liệu",MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
        }
        catch(Exception error){_summary.Text="Chưa tải được dữ liệu kỳ đã chọn. Không thể sửa bảng lương.";MessageBox.Show(this,error.Message,"Không mở được bảng lương");}
        finally{Busy(false);}
    }

    private async Task SaveAsync()
    {
        if(_busy)return;
        if(!CanEditPeriod)
        {
            MessageBox.Show(this,$"Chưa mở được dữ liệu bảng lương tháng {_month.Value:00} năm {_year.Value}. Bấm Mở bảng lương để kiểm tra.","Chưa có dữ liệu",MessageBoxButtons.OK,MessageBoxIcon.Information);
            return;
        }
        if(_table is null || !_grid.EndEdit())return;
        BindingContext?[_table]?.EndCurrentEdit();
        Busy(true);
        try
        {
            var edited=_table.Rows.Cast<DataRow>().Select((row,index)=>ReadAmounts(row,_originals[index]) with {
                Status=(string)row["Trạng thái"],PenaltyReason=(string)row["Lý do phạt"],PositionAllowanceReason=(string)row["Ghi chú PC chức vụ"]}).ToList();
            int count=await _service.SuaCaKyAsync(_originals,edited);
            _table.AcceptChanges();Saved|=count>0;
            MessageBox.Show(this,$"Đã lưu {count} bảng lương thay đổi.","Bảng lương");
            Busy(false);await LoadAsync();
        }
        catch(Exception error){MessageBox.Show(this,error.Message,"Chưa lưu được bảng lương");}
        finally{Busy(false);}
    }

    private static Payroll ReadAmounts(DataRow row,Payroll original)=>original with {
        WorkDays=(decimal)row["Ngày công"],BaseSalary=(decimal)row["Lương cơ bản"],
        HolidayBonus=(decimal)row["Thưởng lễ/Tết"],ProjectBonus=(decimal)row["Thưởng dự án"],
        SeniorityAllowance=(decimal)row["PC thâm niên"],ProjectAllowance=(decimal)row["PC dự án"],
        PositionAllowance=(decimal)row["Phụ cấp chức vụ"],Penalty=(decimal)row["Tiền phạt"]};

    private void EditEmployeePayroll(int rowIndex)
    {
        if(_busy || !CanEditPeriod || _table is null || !_grid.EndEdit())return;
        BindingContext?[_table]?.EndCurrentEdit();
        if(_grid.Rows[rowIndex].DataBoundItem is not DataRowView view)return;
        string id=Convert.ToString(view["Mã"])??"";
        var payroll=_originals.FirstOrDefault(item=>item.Id==id);
        if(payroll is null)return;
        using var dialog=new Form {Text=$"Sửa bảng lương {payroll.Id}",ClientSize=new Size(1000,620),MinimumSize=new Size(840,540),BackColor=Color.FromArgb(243,246,250),
            StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,MinimizeBox=false,MaximizeBox=false,Font=Font};
        var navy=Color.FromArgb(36,58,79);var green=Color.FromArgb(22,128,96);var muted=Color.FromArgb(102,119,137);
        var root=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Margin=Padding.Empty};
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,100));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,76));
        var header=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Padding=new Padding(24,16,24,14),BackColor=navy,Margin=Padding.Empty};
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute,36));header.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        header.Controls.Add(new Label {Text="Sửa thông tin bảng lương",Dock=DockStyle.Fill,ForeColor=Color.White,Font=new Font("Segoe UI",18,FontStyle.Bold)},0,0);
        string employee=payroll.EmployeeName.StartsWith(payroll.EmployeeId,StringComparison.OrdinalIgnoreCase)?payroll.EmployeeName:$"{payroll.EmployeeId} — {payroll.EmployeeName}";
        header.Controls.Add(new Label {Text=employee,Dock=DockStyle.Fill,ForeColor=Color.FromArgb(206,221,233),AutoEllipsis=true},0,1);
        header.Controls.Add(new Label {Text=$"KỲ LƯƠNG  {payroll.SalaryMonth:00}/{payroll.SalaryYear}\n\n{payroll.Id}",Dock=DockStyle.Fill,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleRight},1,0);header.SetRowSpan(header.GetControlFromPosition(1,0)!,2);
        root.Controls.Add(header,0,0);
        var layout=new TableLayoutPanel {Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,RowCount=2,Padding=new Padding(18)};
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,276));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,100));
        NumericUpDown Amount(string column)=>new() {Minimum=0,Maximum=9999999999999999.99m,DecimalPlaces=2,ThousandsSeparator=true,Value=(decimal)view[column],TextAlign=HorizontalAlignment.Right,BorderStyle=BorderStyle.FixedSingle};
        string[] amountColumns=["Ngày công","Lương cơ bản","Thưởng lễ/Tết","Thưởng dự án","PC thâm niên","PC dự án","Phụ cấp chức vụ","Tiền phạt","Thực nhận"];
        var amounts=amountColumns.ToDictionary(column=>column,Amount);
        amounts["Ngày công"].Maximum=366;
        var status=new ComboBox {DropDownStyle=ComboBoxStyle.DropDown,MaxLength=50};
        status.Items.AddRange(["Chờ chi trả","Đã chi trả"]);status.Text=Convert.ToString(view["Trạng thái"]);
        TableLayoutPanel Card(string title,int fields)
        {
            var card=new TableLayoutPanel {Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(18,12,18,10),Margin=new Padding(5),ColumnCount=1,RowCount=fields+1};
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));card.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
            card.Controls.Add(new Label {Text=title,Dock=DockStyle.Fill,ForeColor=navy,Font=new Font("Segoe UI",10,FontStyle.Bold)},0,0);
            for(int i=0;i<fields;i++)card.RowStyles.Add(new RowStyle(SizeType.Percent,100f/fields));
            return card;
        }
        void Field(TableLayoutPanel card,int row,string caption,Control input)
        {
            var field=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=new Padding(0,0,0,5)};
            field.RowStyles.Add(new RowStyle(SizeType.Absolute,20));field.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            field.Controls.Add(new Label {Text=caption,Dock=DockStyle.Fill,ForeColor=muted,Font=new Font("Segoe UI",9)},0,0);
            input.Dock=DockStyle.Fill;input.Margin=new Padding(0,1,0,0);field.Controls.Add(input,0,1);card.Controls.Add(field,0,row);
        }
        var salary=Card("NGÀY CÔNG & THƯỞNG",4);var allowances=Card("PHỤ CẤP & KHẤU TRỪ",4);
        for(int index=0;index<4;index++)Field(salary,index+1,amountColumns[index],amounts[amountColumns[index]]);
        for(int index=4;index<8;index++)Field(allowances,index-3,amountColumns[index],amounts[amountColumns[index]]);
        layout.Controls.Add(salary,0,0);layout.Controls.Add(allowances,1,0);
        var net=Card("LƯƠNG THỰC NHẬN · TỰ TÍNH (đ)",1);
        amounts["Thực nhận"].Dispose();amounts.Remove("Thực nhận");
        var netValue=new Label {Text=$"{view["Thực nhận"]:N2}",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight,
            Font=new Font("Segoe UI",16,FontStyle.Bold),ForeColor=green};
        net.Controls.Add(netValue,0,1);
        void UpdateNet()
        {
            try
            {
                var edited=payroll with {WorkDays=amounts["Ngày công"].Value,BaseSalary=amounts["Lương cơ bản"].Value,
                    HolidayBonus=amounts["Thưởng lễ/Tết"].Value,ProjectBonus=amounts["Thưởng dự án"].Value,
                    SeniorityAllowance=amounts["PC thâm niên"].Value,ProjectAllowance=amounts["PC dự án"].Value,
                    PositionAllowance=amounts["Phụ cấp chức vụ"].Value,Penalty=amounts["Tiền phạt"].Value};
                netValue.Text=BangLuongBUS.CalculateEditedNetSalary(edited,_standard_days[payroll.Id]).ToString("N2");
            }
            catch(InvalidOperationException){netValue.Text="Thiếu ngày công chuẩn";}
        }
        foreach(var input in amounts.Values)input.ValueChanged+=(_,_)=>UpdateNet();
        var state=Card("TRẠNG THÁI CHI TRẢ",1);state.Controls.Add(status,0,1);status.Dock=DockStyle.Fill;
        layout.Controls.Add(net,0,1);layout.Controls.Add(state,1,1);
        var footer=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,BackColor=Color.White,Padding=new Padding(24,15,24,15),Margin=Padding.Empty};
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,250));
        footer.Controls.Add(new Label {Text="Cập nhật vào bảng, sau đó chọn Lưu toàn bộ thay đổi để hoàn tất.",Dock=DockStyle.Fill,ForeColor=muted,TextAlign=ContentAlignment.MiddleLeft},0,0);
        var actions=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
        var cancel=new Button {Text="Hủy",Size=new Size(108,38),DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=navy};
        var apply=new Button {Text="Cập nhật",Size=new Size(124,38),FlatStyle=FlatStyle.Flat,BackColor=green,ForeColor=Color.White};apply.FlatAppearance.BorderSize=0;
        apply.Click+=(_,_)=>
        {
            if(string.IsNullOrWhiteSpace(status.Text)){MessageBox.Show(dialog,"Vui lòng nhập trạng thái bảng lương.");return;}
            dialog.DialogResult=DialogResult.OK;
        };
        actions.Controls.Add(cancel);actions.Controls.Add(apply);footer.Controls.Add(actions,1,0);root.Controls.Add(footer,0,2);
        var scroll=new Panel {Dock=DockStyle.Fill,AutoScroll=true};scroll.Controls.Add(layout);
        root.Controls.Add(scroll,0,1);dialog.Controls.Add(root);dialog.AcceptButton=apply;dialog.CancelButton=cancel;
        if(dialog.ShowDialog(TopLevelControl??this)!=DialogResult.OK)return;
        foreach(var (column,input) in amounts)view.Row[column]=input.Value;
        view.Row["Trạng thái"]=status.Text.Trim();
    }
}
