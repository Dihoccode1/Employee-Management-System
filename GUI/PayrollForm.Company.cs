using DAO;

namespace GUI;

internal sealed partial class PayrollForm
{
    private TableLayoutPanel? _company_panel;
    private readonly ComboBox _company_period_type = new() {Name="CompanyPayrollPeriodType",DropDownStyle=ComboBoxStyle.DropDownList,Width=175};
    private readonly Label _company_month_label = new() {Name="CompanyPayrollMonthLabel",Text="Tháng:",AutoSize=true,Margin=new Padding(3,6,8,0)};
    private bool CompanyAnnualMode => _company_period_type.SelectedIndex==1;
    private bool CompanyQuarterMode => _company_period_type.SelectedIndex==2;
    private bool CompanySummaryMode => CompanyAnnualMode || CompanyQuarterMode;
    private readonly Label _company_quarter_label=new() {Text="Quý:",AutoSize=true,Margin=new Padding(3,6,8,0)};
    private readonly ComboBox _company_quarter_selector=new() {Name="CompanyPayrollQuarterSelector",DropDownStyle=ComboBoxStyle.DropDownList,Width=115};
    private readonly ComboBox _company_month = new() {Name="CompanyPayrollMonth",DropDownStyle=ComboBoxStyle.DropDownList,Width=115};
    private readonly NumericUpDown _company_year = new() {Name="CompanyPayrollYear",Minimum=1753,Maximum=9999,Value=DateTime.Today.Year,Width=100};
    private readonly TextBox _company_quarter = new() {Name="CompanyPayrollQuarter",ReadOnly=true,Width=70,BackColor=Color.White};
    private readonly Label _company_summary = new() {Name="CompanyPayrollSummary",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.FromArgb(22,128,96)};
    private readonly Label _company_hint = new() {Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
    private readonly Label _company_empty_label=new()
    {
        Name="CompanyPayrollEmptyMessage",TextAlign=ContentAlignment.MiddleCenter,
        ForeColor=Color.FromArgb(85,100,115),BackColor=Color.White,
        Font=new Font("Segoe UI",12f),Visible=false
    };
    private bool _company_load_failed;
    private bool _company_calculating;
    private readonly Button _company_calculate=new() {Name="CalculateCompanyPayroll",Text="Tính lương",AutoSize=true,Height=32};
    private readonly Button _company_save = new() {Name="SaveCompanyPayroll",Text="Lưu bảng lương công ty",AutoSize=true,Height=32};
    private readonly Button _company_export = new() {Name="ExportCompanyPayroll",Text="Xuất Excel toàn công ty",AutoSize=true,Height=32};
    private readonly System.Windows.Forms.Timer _company_timer = new() {Interval=300};
    private CompanyPayrollReport? _company_report;
    private bool _company_binding, _company_period_loaded;
    private int _company_version;

    private void InitializeCompanyPayroll()
    {
        _company_period_type.Items.AddRange(["Bảng lương tháng","Bảng lương năm","Bảng lương quý"]);
        _company_period_type.SelectedIndex=0;
        _company_month.Items.AddRange(Enumerable.Range(1,12).Select(month=>(object)$"Tháng {month}").ToArray());
        _company_month.SelectedIndex=DateTime.Today.Month-1;
        _company_quarter.Text=((DateTime.Today.Month-1)/3+1).ToString();
        _company_quarter_selector.Items.AddRange(Enumerable.Range(1,4).Select(quarter=>(object)$"Quý {quarter}").ToArray());
        _company_quarter_selector.SelectedIndex=(DateTime.Today.Month-1)/3;
        _company_panel=new TableLayoutPanel {Name="CompanyPayrollEditor",ColumnCount=1,RowCount=4,Padding=new Padding(8)};
        _company_panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int height in new[]{40,34,34,40}) _company_panel.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
        var period=new FlowLayoutPanel {Dock=DockStyle.Fill,WrapContents=false};
        void Caption(string text)=>period.Controls.Add(new Label {Text=text,AutoSize=true,Margin=new Padding(3,6,8,0)});
        Caption("Loại:");period.Controls.Add(_company_period_type);
        period.Controls.Add(_company_month_label);period.Controls.Add(_company_month);
        period.Controls.Add(_company_quarter_label);period.Controls.Add(_company_quarter_selector);
        Caption("Năm:");period.Controls.Add(_company_year);
        _company_quarter.Visible=false;
        _company_panel.Controls.Add(period,0,0);
        _company_hint.Text="Tự tìm công tháng, chức vụ, dự án tham gia, phụ cấp và khen thưởng của từng nhân viên. Các ô tiền chỉ để xem.";
        _company_panel.Controls.Add(_company_hint,0,1);
        _company_panel.Controls.Add(_company_summary,0,2);
        var actions=new FlowLayoutPanel {Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};
        _company_calculate.Click+=async (_,_)=>await RunAsync(CalculateCompanyAsync);
        _company_save.Click+=async (_,_)=>await RunAsync(SaveCompanyAsync);
        _company_export.Click+=(_,_)=>ExportCompanyExcel();
        actions.Controls.AddRange([_company_calculate,_company_save,_company_export]);
        _company_panel.Controls.Add(actions,0,3);
        ConfigureAddModeView(_company_panel,164);
        AddColumn(nameof(CompanyPayrollRow.Projects),"Dự án tham gia");
        AddColumn(nameof(CompanyPayrollRow.Note),"Ghi chú");
        AddColumn(nameof(CompanyPayrollRow.MonthCount),"Số tháng");
        _grid.Controls.Add(_company_empty_label);
        InitializeCompanyMissingData();
        _grid.DataBindingComplete+=(_,_)=>{UpdateCompanyColumns();UpdateCompanyEmptyMessage();};
        _grid.EnabledChanged+=(_,_)=>UpdateCompanyEmptyMessage();
        _grid.SizeChanged+=(_,_)=>PositionCompanyEmptyMessage();
        _grid.ColumnHeadersHeightChanged+=(_,_)=>PositionCompanyEmptyMessage();
        _company_month.SelectedIndexChanged+=(_,_)=>CompanyPeriodChanged();
        _company_quarter_selector.SelectedIndexChanged+=(_,_)=>CompanyPeriodChanged();
        _company_year.ValueChanged+=(_,_)=>CompanyPeriodChanged();
        _company_period_type.SelectedIndexChanged+=(_,_)=>CompanyPeriodChanged();
        _company_timer.Tick+=async (_,_)=>
        {
            if(IsBusy) return;
            _company_timer.Stop();
            if(IsAddMode) await RunAsync(LoadCompanyCoreAsync);
        };
        Disposed+=(_,_)=>{_company_version++;_company_timer.Dispose();};
        RenderCompanyRows();
        UpdateCompanyPeriodControls();
    }

    protected override void OnActionChanged()
    {
        if(_company_panel is null) return;
        _company_timer.Stop();
        ApplySearch();
        UpdateCompanyColumns();
        if(IsAddMode && _company_report is null) _company_timer.Start();
    }

    protected override bool IsEditPageOpen=>Controls.OfType<CompanyPayrollEditDialog>().Any();
    protected override bool ShowEditAction=>false;

    protected override Task<bool> EditRecordsAsync()
    {
        if(Controls.OfType<CompanyPayrollEditDialog>().FirstOrDefault() is {} existing)
        {
            existing.BringToFront();return Task.FromResult(true);
        }
        if(!CanChangeAction())return Task.FromResult(true);
        var selected=GetPayrollRecord(_grid.CurrentRow?.DataBoundItem);
        var dialog=new CompanyPayrollEditDialog(_service,selected?.SalaryMonth??_company_month.SelectedIndex+1,
            selected?.SalaryYear??(int)_company_year.Value);
        dialog.TopLevel=false;dialog.FormBorderStyle=FormBorderStyle.None;
        dialog.MinimumSize=Size.Empty;
        _company_timer.Stop();
        dialog.FormClosed+=async (_,_)=>
        {
            Controls.Remove(dialog);
            if(!IsDisposed)RefreshActionPresentation();
            await Task.Yield();
            if(!IsDisposed && dialog.Saved)await RunAsync(async ()=>
            {
                var all=await _service.LayDanhSachAsync();
                if(IsDisposed)return;
                SetRecords(all);LoadStatusFilter(all);
                if(IsAddMode)await LoadCompanyCoreAsync();
            });
        };
        ShowPageBelowToolbar(dialog);dialog.Show();RefreshActionPresentation();
        return Task.FromResult(true);
    }

    protected override bool CanChangeAction()
    {
        if(Controls.OfType<CompanyPayrollDeleteDialog>().FirstOrDefault() is {} deleting)
        {
            deleting.Close();
            if(!deleting.IsDisposed && deleting.Parent is not null)return false;
        }
        var page=Controls.OfType<CompanyPayrollEditDialog>().FirstOrDefault();
        if(page is null)return true;
        page.Close();
        return page.IsDisposed || page.Parent is null;
    }

    private static Payroll? GetPayrollRecord(object? value)=>value switch
    {Payroll payroll=>payroll,CompanyPayrollRow row=>row.Payroll,_=>null};

    private void UpdateCompanyColumns()
    {
        foreach(DataGridViewColumn column in _grid.Columns)
        {
            if(column.DataPropertyName is nameof(CompanyPayrollRow.Projects) or nameof(CompanyPayrollRow.Note) or nameof(Payroll.SalaryQuarter))
            {
                column.Visible=false;
            }
            if(IsAddMode && column.DataPropertyName==nameof(Payroll.EmployeeName)) column.MinimumWidth=175;
            if(column.DataPropertyName==nameof(Payroll.SalaryMonth)) column.Visible=!(IsAddMode && CompanySummaryMode);
            if(column.DataPropertyName==nameof(CompanyPayrollRow.MonthCount)) column.Visible=IsAddMode && CompanySummaryMode;
            if(column.DataPropertyName==nameof(Payroll.Id)) column.Visible=!(IsAddMode && CompanySummaryMode);
            if(column.DataPropertyName==nameof(Payroll.BaseSalary)) column.HeaderText=IsAddMode && CompanySummaryMode
                ? CompanyQuarterMode?"Lương theo công quý":"Lương theo công năm":"Lương cơ bản";
        }
    }

    private void CompanyPeriodChanged()
    {
        UpdateCompanyPeriodControls();
        _company_quarter.Text=(CompanyQuarterMode?_company_quarter_selector.SelectedIndex+1:(_company_month.SelectedIndex)/3+1).ToString();
        if(_company_binding || _company_panel is null) return;
        _company_version++;
        _company_timer.Stop();
        _company_report=null;
        _company_load_failed=false;
        _company_calculating=false;
        RenderCompanyRows();
        _company_summary.Text="Đang tổng hợp bảng lương công ty theo kỳ đã chọn...";
        if(IsAddMode) _company_timer.Start();
    }

    private void UpdateCompanyPeriodControls()
    {
        _company_month.Visible=_company_month_label.Visible=!CompanySummaryMode;
        _company_quarter_selector.Visible=_company_quarter_label.Visible=CompanyQuarterMode;
        _company_save.Visible=!CompanySummaryMode;
        _company_calculate.Text=CompanySummaryMode?"Cập nhật bảng":"Tính lương";
        UpdateCompanyColumns();
    }

    private async Task LoadCompanyPeriodAsync()
    {
        if(!_company_period_loaded)
        {
            var latest=monthly_attendance_records.Where(item=>item.Year<DateTime.Today.Year || item.Year==DateTime.Today.Year && item.Month<=DateTime.Today.Month)
                .OrderByDescending(item=>item.Year).ThenByDescending(item=>item.Month).FirstOrDefault();
            _company_binding=true;
            try
            {
                _company_month.SelectedIndex=(latest?.Month??DateTime.Today.Month)-1;
                _company_quarter_selector.SelectedIndex=_company_month.SelectedIndex/3;
                _company_year.Value=latest?.Year??DateTime.Today.Year;
            }
            finally {_company_binding=false;}
            _company_period_loaded=true;
        }
        if(IsAddMode) await LoadCompanyCoreAsync();
    }

    private Task LoadCompanyCoreAsync()=>LoadCompanyReportAsync(false);
    private Task CalculateCompanyAsync()=>LoadCompanyReportAsync(true);

    private async Task LoadCompanyReportAsync(bool calculate)
    {
        int version=++_company_version;
        bool annual=CompanyAnnualMode;
        bool quarterly=CompanyQuarterMode;
        int quarter=_company_quarter_selector.SelectedIndex+1;
        int month=_company_month.SelectedIndex+1,year=(int)_company_year.Value;
        _company_timer.Stop();
        _company_report=null;
        _company_load_failed=false;
        _company_calculating=calculate && !CompanySummaryMode;
        UpdateCompanyEmptyMessage();
        _company_save.Enabled=_company_export.Enabled=false;
        _company_summary.Text=quarterly?$"Đang tổng hợp bảng lương quý {quarter}/{year}...":annual?$"Đang tổng hợp bảng lương năm {year}..."
            :calculate?$"Đang tính lương tạm cho kỳ {month:00}/{year}...":$"Đang tải bảng lương đã lưu kỳ {month:00}/{year}...";
        try
        {
            var report=quarterly?await _service.CompanyPayroll.PreviewQuarterAsync(quarter,year)
                :annual?await _service.CompanyPayroll.PreviewAnnualAsync(year)
                :calculate?await _service.CompanyPayroll.PreviewAsync(month,year):await _service.CompanyPayroll.GetSavedAsync(month,year);
            if(IsDisposed || version!=_company_version) return;
            _company_report=report;
            RenderCompanyRows();
        }
        catch
        {
            if(!IsDisposed) {_company_load_failed=true;_company_summary.Text="Chưa tải được bảng lương. Bấm Tải lại để thử lại.";RenderCompanyRows();}
            throw;
        }
        finally{if(version==_company_version)_company_calculating=false;}
    }

    private void RenderCompanyRows()
    {
        string term=_search_box.Text.Trim();
        _grid.DataSource=_company_report?.Rows.Where(row=>
            $"{row.Id} {row.EmployeeId} {row.EmployeeName} {row.DepartmentName} {row.Projects} {row.Note} {row.Status}".Contains(term,StringComparison.OrdinalIgnoreCase)).ToList()??[];
        UpdateCompanyEmptyMessage();
        _company_save.Enabled=_company_report is {IsSummary:false,IsCalculated:true,UnsavedCount:>0};
        _company_save.Text=_company_report switch
        {
            {IsSummary:true} => "Lưu bảng lương công ty",
            {IsCalculated:false} => "Lưu bảng lương công ty",
            {Rows.Count:0} => "Lưu bảng lương công ty",
            {UnsavedCount:0} => "Đã lưu toàn bộ kỳ này",
            {UnsavedCount:var count} => $"Lưu {count} bảng lương mới",
            _ => "Lưu bảng lương công ty"
        };
        _company_export.Enabled=_company_report is {Rows.Count:>0};
        if(_company_report is not { } report) return;
        if(report.Rows.Count==0)
        {
            _company_summary.Text="Kỳ đã chọn chưa có dữ liệu lương.";
            _company_hint.Text=report.IsSummary
                ? "Chưa có bảng lương tháng nào trong kỳ này. Chọn kỳ khác để xem."
                :report.IsCalculated?"Chưa có công tháng phù hợp để tính lương. Bổ sung công tháng rồi bấm Tính lương lại. Chưa có dữ liệu nào được lưu."
                :"Bấm Tính lương để lập bản tính tạm từ chấm công, dự án, phụ cấp và thưởng của kỳ. Chỉ bấm Lưu mới ghi bảng lương.";
            return;
        }
        if(report.IsSummary)
        {
            _company_save.Enabled=false;
            string period=report.IsQuarterly?$"Quý {report.Quarter}/{report.Year}":$"Năm {report.Year}";
            string unit=report.IsQuarterly?"quý":"năm";
            _company_summary.Text=$"{period} | {report.Rows.Count} nhân viên | Có lương tháng: {report.SavedCount} | Chưa có lương: {report.MissingCount} | Tổng thực nhận {unit}: {report.TotalNetSalary:N0} đ";
            _company_hint.Text=$"Tổng hợp các bảng lương tháng đã lưu trong {unit}. Nhấp đúp dòng nhân viên để xem từng tháng và tháng còn thiếu; không lưu thêm chứng từ {unit} riêng.";
            return;
        }
        _company_summary.Text=$"Kỳ {report.Month:00}/{report.Year} | {report.Rows.Count} nhân viên | Đã lưu: {report.SavedCount} | Chưa lưu: {report.UnsavedCount} | Trong đó thiếu dữ liệu: {report.MissingCount} | Tổng thực nhận: {report.TotalNetSalary:N0} đ";
        if(!report.IsCalculated)
        {
            _company_hint.Text="Đang xem bảng lương đã lưu. Bấm Tính lương để lập bản tính tạm cho những nhân viên còn thiếu trong kỳ; bấm Lưu mới ghi dữ liệu.";
            return;
        }
        _company_hint.Text=report.MissingCount>0
            ? $"Thiếu dữ liệu: {string.Join(", ",report.Rows.Where(row=>row.Payroll is null).Take(5).Select(row=>row.EmployeeId))}. Nhấp đúp dòng nhân viên để xem nguyên nhân và bổ sung công tháng trước khi lưu."
            : "Mỗi nhân viên một dòng trong kỳ. Giữ nguyên bảng lương đã lưu; nút Lưu chỉ tạo các dòng còn thiếu, không cộng trùng khoản tiền.";
        if(report.NewCount==0)
            _company_hint.Text=report.MissingCount==0
                ? "Kỳ này đã lưu toàn bộ bảng lương."
                : $"Không có dòng mới đủ dữ liệu để lưu; {report.SavedCount} dòng đã lưu, {report.MissingCount} nhân viên thiếu dữ liệu. Nhấp đúp dòng nhân viên để xem nguyên nhân.";
        if(report.Rows.Any(row=>!row.IsSaved))
            _company_hint.Text+=" Đây là bản tính tạm, mã mới là mã tạm; chỉ ghi bảng lương và các khoản mới khi bấm Lưu.";
    }

    private void UpdateCompanyEmptyMessage()
    {
        if(!IsAddMode)
        {
            _company_empty_label.Visible=_grid.Rows.Count==0;
            if(!_company_empty_label.Visible)return;
            _company_empty_label.Text=IsBusy
                ? "Đang tải bảng lương từ database...\nCác ô tìm kiếm sẽ mở lại sau khi tải xong."
                : payroll_load_failed
                    ? "Chưa tải được dữ liệu bảng lương.\nBấm Tải lại để thử lại."
                    : Records.Count==0
                        ? "Hiện chưa có bảng lương đã lưu.\nLập bảng lương ở mục Thêm và bấm Lưu trước khi tìm kiếm."
                        : "Không tìm thấy bảng lương phù hợp.\nThay đổi điều kiện hoặc bấm Xóa bộ lọc để xem lại dữ liệu.";
            PositionCompanyEmptyMessage();
            return;
        }
        _company_empty_label.Visible=IsAddMode && _grid.Rows.Count==0;
        if(!_company_empty_label.Visible)return;
        var report=_company_report;
        string period=CompanyQuarterMode?$"quý {_company_quarter_selector.SelectedIndex+1}/{(int)_company_year.Value}"
            :CompanyAnnualMode?$"năm {(int)_company_year.Value}":$"tháng {_company_month.SelectedIndex+1:00}/{(int)_company_year.Value}";
        _company_empty_label.Text=_company_load_failed
            ? "Chưa tải được bảng lương.\nBấm Tải lại để thử lại."
            :report is null?_company_calculating?"Đang tính lương tạm...":"Đang tải bảng lương..."
            :report.Rows.Count==0?$"Hiện chưa có bảng lương {period}."+(report.IsSummary?""
                :report.IsCalculated?"\nChưa có công tháng phù hợp để tính lương.":"\nBấm Tính lương để lập bản tính tạm.")
            :$"Không tìm thấy bảng lương phù hợp với từ khóa tìm kiếm trong {period}.";
        PositionCompanyEmptyMessage();
    }

    private void PositionCompanyEmptyMessage()
    {
        int header=_grid.ColumnHeadersVisible?_grid.ColumnHeadersHeight:0;
        int horizontal=_grid.Controls.OfType<HScrollBar>().FirstOrDefault(bar=>bar.Visible)?.Height??0;
        int vertical=_grid.Controls.OfType<VScrollBar>().FirstOrDefault(bar=>bar.Visible)?.Width??0;
        _company_empty_label.SetBounds(1,header+1,Math.Max(0,_grid.ClientSize.Width-vertical-2),
            Math.Max(0,_grid.ClientSize.Height-header-horizontal-2));
        _company_empty_label.BringToFront();
    }

    private async Task SaveCompanyAsync()
    {
        if(CompanySummaryMode || _company_report is not {IsSummary:false,IsCalculated:true,UnsavedCount:>0} draft) return;
        if(draft.Month!=_company_month.SelectedIndex+1 || draft.Year!=(int)_company_year.Value)
            throw new InvalidOperationException("Kỳ đã thay đổi. Bấm Tính lương lại trước khi lưu.");
        var result=await _service.CompanyPayroll.SaveCalculatedAsync(draft);
        if(IsDisposed) return;
        var all=await _service.LayDanhSachAsync();
        if(IsDisposed) return;
        SetRecords(all);LoadStatusFilter(all);
        _company_report=result.Report;
        RenderCompanyRows();
        _company_hint.Text=$"Đã lưu {result.Created} bảng lương mới. Có thể xuất Excel toàn công ty ngay bên dưới.";
    }

    private void ExportCompanyExcel()
    {
        if(_company_report is not {} report) return;
        using var dialog=new SaveFileDialog {Filter="Excel (*.xlsx)|*.xlsx",DefaultExt="xlsx",AddExtension=true,
            FileName=report.IsQuarterly?$"BangLuongCongTy_Quy_{report.Quarter}_{report.Year}.xlsx"
                :report.IsAnnual?$"BangLuongCongTy_Nam_{report.Year}.xlsx":$"BangLuongCongTy_{report.Year}_{report.Month:00}.xlsx",Title="Xuất bảng lương toàn công ty",OverwritePrompt=true};
        if(dialog.ShowDialog(TopLevelControl??this)!=DialogResult.OK) return;
        try {_service.CompanyPayroll.ExportExcel(dialog.FileName,report);MessageBox.Show(this,"Đã xuất bảng lương toàn công ty, gồm dòng tổng cộng.","Xuất Excel",MessageBoxButtons.OK,MessageBoxIcon.Information);}
        catch(Exception error){MessageBox.Show(this,error.Message,"Xuất Excel",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
