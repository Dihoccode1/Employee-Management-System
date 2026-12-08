using DAO;

namespace GUI;

internal sealed partial class PayrollForm
{
    protected override bool IsDeletePageOpen=>Controls.OfType<CompanyPayrollDeleteDialog>().Any();

    protected override Task<bool> DeleteRecordsAsync()
    {
        if(Controls.OfType<CompanyPayrollDeleteDialog>().FirstOrDefault() is {} existing)
        {existing.BringToFront();return Task.FromResult(true);}
        if(!CanChangeAction())return Task.FromResult(true);
        var selected=GetPayrollRecord(_grid.CurrentRow?.DataBoundItem);
        var page=new CompanyPayrollDeleteDialog(_service.CompanyPayroll,
            selected?.SalaryMonth??_company_month.SelectedIndex+1,selected?.SalaryYear??(int)_company_year.Value);
        page.TopLevel=false;page.FormBorderStyle=FormBorderStyle.None;page.MinimumSize=Size.Empty;
        _company_timer.Stop();
        page.FormClosed+=async (_,_)=>
        {
            Controls.Remove(page);
            if(!IsDisposed)RefreshActionPresentation();
            await Task.Yield();
            if(!IsDisposed && page.Deleted)await RunAsync(async ()=>
            {
                var all=await _service.LayDanhSachAsync();
                if(IsDisposed)return;
                SetRecords(all);LoadStatusFilter(all);_company_report=null;
                if(IsAddMode)await LoadCompanyCoreAsync();else ApplySearch();
            });
        };
        ShowPageBelowToolbar(page);page.Show();RefreshActionPresentation();
        return Task.FromResult(true);
    }
}
