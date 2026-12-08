using DAO;

namespace GUI;

internal sealed partial class EmployeeAllowanceForm
{
    private readonly ComboBox _company_month=new() {Name="CompanyAllowanceMonth",DropDownStyle=ComboBoxStyle.DropDownList,Width=120};
    private readonly NumericUpDown _company_year=new() {Name="CompanyAllowanceYear",Minimum=1753,Maximum=9999,Value=DateTime.Today.Year,Width=100};
    private readonly Label _company_summary=new() {Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.FromArgb(22,128,96)};
    private readonly Label _company_hint=new() {Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    private readonly Button _company_save=new() {Name="SaveCompanyAllowance",Text="Lưu phụ cấp công ty",AutoSize=true,Height=32};
    private readonly Button _company_export=new() {Text="Xuất Excel toàn công ty",AutoSize=true,Height=32};
    private readonly System.Windows.Forms.Timer _company_timer=new() {Interval=300};
    private CompanyAllowanceReport? _company_report;
    private bool _company_binding,_company_period_loaded;
    private int _company_version;

    private void InitializeCompanyAllowance()
    {
        _company_month.Items.AddRange(Enumerable.Range(1,12).Select(month=>(object)$"Tháng {month}").ToArray());
        _company_month.SelectedIndex=DateTime.Today.Month-1;
        var panel=new TableLayoutPanel {Name="CompanyAllowanceEditor",ColumnCount=1,RowCount=4,Padding=new Padding(8)};
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int height in new[]{40,34,34,40}) panel.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
        var period=new FlowLayoutPanel {Dock=DockStyle.Fill,WrapContents=false};
        period.Controls.Add(new Label {Text="Tháng:",AutoSize=true,Margin=new Padding(3,6,8,0)});period.Controls.Add(_company_month);
        period.Controls.Add(new Label {Text="Năm:",AutoSize=true,Margin=new Padding(12,6,8,0)});period.Controls.Add(_company_year);
        panel.Controls.Add(period,0,0);
        _company_hint.Text="Tự xét bậc thâm niên, ngày công và dự án tham gia theo quy định; không nhập tiền từng nhân viên.";
        panel.Controls.Add(_company_hint,0,1);panel.Controls.Add(_company_summary,0,2);
        var actions=new FlowLayoutPanel {Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
        var calculate=new Button {Text="Tính lại toàn công ty",AutoSize=true,Height=32};
        calculate.Click+=async (_,_)=>await RunAsync(LoadCompanyAllowanceCoreAsync);
        _company_save.Click+=async (_,_)=>await RunAsync(SaveCompanyAllowanceAsync);
        _company_export.Click+=(_,_)=>ExportCompanyAllowanceExcel();
        actions.Controls.AddRange([calculate,_company_save,_company_export]);panel.Controls.Add(actions,0,3);
        ConfigureAddModeView(panel,164);
        AddColumn(nameof(CompanyAllowanceRow.Note),"Ghi chú");
        _grid.DataBindingComplete+=(_,_)=>SetCompanyAllowanceColumns();
        _company_month.SelectedIndexChanged+=(_,_)=>CompanyAllowancePeriodChanged();
        _company_year.ValueChanged+=(_,_)=>CompanyAllowancePeriodChanged();
        _company_timer.Tick+=async (_,_)=>
        {
            if(IsBusy)return;
            _company_timer.Stop();
            if(IsAddMode)await RunAsync(LoadCompanyAllowanceCoreAsync);
        };
        Disposed+=(_,_)=>{_company_version++;_company_timer.Dispose();};
        RenderCompanyAllowanceRows();
    }

    protected override void ApplySearch()
    {
        if(IsAddMode)RenderCompanyAllowanceRows();else base.ApplySearch();
    }
    protected override void OnActionChanged()
    {
        _company_timer.Stop();ApplySearch();SetCompanyAllowanceColumns();
        if(IsAddMode && _company_report is null)_company_timer.Start();
    }
    private void SetCompanyAllowanceColumns()
    {
        foreach(DataGridViewColumn column in _grid.Columns)
            if(column.DataPropertyName==nameof(CompanyAllowanceRow.Note))column.Visible=IsAddMode;
    }
    private void CompanyAllowancePeriodChanged()
    {
        if(_company_binding)return;
        _company_version++;_company_timer.Stop();_company_report=null;RenderCompanyAllowanceRows();
        _company_summary.Text="Đang tổng hợp phụ cấp theo kỳ đã chọn...";
        if(IsAddMode)_company_timer.Start();
    }
    private async Task LoadCompanyAllowancePeriodAsync()
    {
        if(!_company_period_loaded)
        {
            var period=await _service.CompanyAllowance.GetLatestPeriodAsync();
            _company_binding=true;
            try {_company_month.SelectedIndex=period.Month-1;_company_year.Value=period.Year;}
            finally {_company_binding=false;}
            _company_period_loaded=true;
        }
        if(IsAddMode)await LoadCompanyAllowanceCoreAsync();
        else _company_report=null;
    }
    private async Task LoadCompanyAllowanceCoreAsync()
    {
        int version=++_company_version;
        _company_timer.Stop();_company_report=null;RenderCompanyAllowanceRows();
        _company_summary.Text="Đang xét phụ cấp nhân viên...";
        var report=await _service.CompanyAllowance.PreviewAsync(_company_month.SelectedIndex+1,(int)_company_year.Value);
        if(IsDisposed || version!=_company_version)return;
        _company_report=report;RenderCompanyAllowanceRows();
    }
    private void RenderCompanyAllowanceRows()
    {
        string term=_search_box.Text.Trim();
        _grid.DataSource=_company_report?.Rows.Where(row=>$"{row.Id} {row.EmployeeId} {row.EmployeeName} {row.RuleName} {row.ProjectName} {row.Reason} {row.Note}"
            .Contains(term,StringComparison.OrdinalIgnoreCase)).ToList()??[];
        _company_save.Enabled=_company_report is {NewCount:>0};
        _company_save.Text=_company_report is {NewCount:>0} report?$"Lưu {report.NewCount} khoản phụ cấp mới":"Không có khoản mới để lưu";
        _company_export.Enabled=_company_report is {Rows.Count:>0};
        if(_company_report is not {} result)return;
        _company_summary.Text=$"Kỳ {result.Month:00}/{result.Year} | Đã có: {result.SavedCount} khoản | Chưa lưu: {result.NewCount} khoản | Thiếu dữ liệu: {result.MissingCount} nhân viên | Tổng phụ cấp: {result.Total:N0} đ";
        _company_hint.Text=result.NewCount==0?"Không có khoản mới đủ điều kiện. Khoản đã có không tạo lại; dùng Sửa để thay đổi chứng từ đã lưu."
            : "Chỉ lưu các khoản mới đủ điều kiện; các dòng thiếu công hoặc không đủ điều kiện được giữ lại để xem nguyên nhân.";
    }
    private async Task SaveCompanyAllowanceAsync()
    {
        if(_company_report is not {NewCount:>0} report)return;
        if(report.MissingCount>0 && MessageBox.Show(this,$"Lưu {report.NewCount} khoản đủ điều kiện? {report.MissingCount} nhân viên thiếu dữ liệu sẽ được bỏ qua.",
            "Lưu phụ cấp công ty",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        var result=await _service.CompanyAllowance.SaveAsync(_company_month.SelectedIndex+1,(int)_company_year.Value);
        if(IsDisposed)return;
        SetRecords(await _service.LayDanhSachAsync());
        _company_report=result.Report;RenderCompanyAllowanceRows();
        _company_hint.Text=$"Đã lưu {result.Created} khoản phụ cấp mới. Bảng lương đã lưu giữ nguyên; không tự tính lại.";
    }
    private void ExportCompanyAllowanceExcel()
    {
        if(_company_report is not {} report)return;
        using var dialog=new SaveFileDialog {Filter="Excel (*.xlsx)|*.xlsx",DefaultExt="xlsx",AddExtension=true,OverwritePrompt=true,
            FileName=$"PhuCapCongTy_{report.Year}_{report.Month:00}.xlsx"};
        if(dialog.ShowDialog(TopLevelControl??this)!=DialogResult.OK)return;
        try {_service.CompanyAllowance.ExportExcel(dialog.FileName,report);MessageBox.Show(this,"Đã xuất phụ cấp toàn công ty.","Xuất Excel",MessageBoxButtons.OK,MessageBoxIcon.Information);}
        catch(Exception error){MessageBox.Show(this,error.Message,"Xuất Excel",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
