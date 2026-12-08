using DAO;

namespace BUS;

public sealed class CompanyAllowanceBUS(CompanyAllowanceDAO dao)
{
    public async Task<(int Month,int Year)> GetLatestPeriodAsync()
    {
        var latest=(await dao.GetPeriodsAsync()).Where(item=>item.Year<DateTime.Today.Year || item.Year==DateTime.Today.Year && item.Month<=DateTime.Today.Month)
            .OrderByDescending(item=>item.Year).ThenByDescending(item=>item.Month).FirstOrDefault();
        return (latest?.Month??DateTime.Today.Month,latest?.Year??DateTime.Today.Year);
    }
    public async Task<CompanyAllowanceReport> PreviewAsync(int month,int year)
    {
        SalaryValidation.MonthRange(month,year);
        return Calculate(month,year,await dao.LoadAsync(month,year));
    }

    public static CompanyAllowanceReport Calculate(int month,int year,CompanyPayrollInputs data)
    {
        var (start,end)=SalaryValidation.MonthRange(month,year);
        var existing=data.Allowances.Where(item=>item.StartDate<=end && (item.EndDate is null || item.EndDate>=start))
            .ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var work=data.Attendance.Where(item=>item.Month==month && item.Year==year).ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var projects=data.Projects.Where(item=>item.JoinedDate<=end && item.StartDate<=end && (item.EndDate is null || item.EndDate>=start))
            .ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var rows=new List<CompanyAllowanceRow>();
        foreach(var employee in data.Employees.Where(item=>existing.Contains(item.Id) || item.IsActive && item.HireDate<=end).OrderBy(item=>item.Id))
        {
            employee.SynchronizeFullName();
            string name=$"{employee.Id} - {employee.FullName}";
            int before=rows.Count;
            foreach(var item in existing[employee.Id]) rows.Add(new CompanyAllowanceRow {EmployeeId=employee.Id,EmployeeName=name,
                Allowance=item,IsSaved=true,Note="Đã có phụ cấp còn hiệu lực trong kỳ; không tạo lại."});
            if(!employee.IsActive) continue;
            if(work[employee.Id].Count()!=1)
            {
                rows.Add(new CompanyAllowanceRow {EmployeeId=employee.Id,EmployeeName=name,MissingData=true,
                    Note=work[employee.Id].Any()?"Trùng công tháng; cần xử lý dữ liệu.":$"Chưa có công tháng {month:00}/{year}."});
                continue;
            }
            var attendance=work[employee.Id].Single();
            var planned=PayrollRuleEvaluationBUS.Evaluate(new PayrollEmployeeProfile {EmployeeId=employee.Id,EmployeeName=employee.FullName,
                HireDate=employee.HireDate,IsActive=employee.IsActive},attendance,data.AllowanceRules,[],existing[employee.Id].ToList(),[]).Allowances;
            foreach(var project in projects[employee.Id].DistinctBy(item=>item.ProjectId,StringComparer.OrdinalIgnoreCase))
            {
                if(existing[employee.Id].Any(item=>item.ProjectId==project.ProjectId)) continue;
                DateTime joined=new[] {start,project.StartDate.Date,project.JoinedDate.Date}.Max();
                foreach(var rule in data.AllowanceRules.Where(rule=>rule.IsProjectAllowance && attendance.ActualWorkDays>=rule.MinimumWorkDays))
                    planned.Add(new EmployeeAllowance {EmployeeId=employee.Id,AllowanceRuleId=rule.Id,ProjectId=project.ProjectId,
                        AllowanceAmount=rule.AllowanceAmount,StartDate=joined,EndDate=project.EndDate?.Date<end?project.EndDate:end,
                        ProjectName=project.ProjectName,RuleName=rule.Name,PaymentStatus="Chờ chi trả",Reason=$"{rule.Name}; kỳ {month:00}/{year}; tham gia {project.ProjectId}."});
            }
            foreach(var item in planned)
                rows.Add(new CompanyAllowanceRow {EmployeeId=employee.Id,EmployeeName=name,Allowance=item with {EmployeeName=name,
                    RuleName=data.AllowanceRules.FirstOrDefault(rule=>rule.Id==item.AllowanceRuleId)?.Name??item.RuleName},
                    Note="Đủ điều kiện; chưa lưu. Số tiền lấy từ quy định."});
            if(rows.Count==before) rows.Add(new CompanyAllowanceRow {EmployeeId=employee.Id,EmployeeName=name,
                Note="Không có khoản phụ cấp đủ điều kiện trong kỳ."});
        }
        return new CompanyAllowanceReport {Month=month,Year=year,Rows=rows};
    }

    public async Task<(CompanyAllowanceReport Report,int Created)> SaveAsync(int month,int year)
    {
        CreationPeriodValidation.Period(month,year,"Kỳ phụ cấp công ty");
        var report=await PreviewAsync(month,year);
        int created=await dao.SaveNewAsync(report);
        return (await PreviewAsync(month,year),created);
    }

    public void ExportExcel(string path,CompanyAllowanceReport report)
    {
        var rows=report.Rows.Select(row=>new object?[]{row.Id,row.EmployeeId,row.EmployeeName,row.RuleName,row.ProjectName,
            row.AllowanceAmount,row.StartDate?.ToString("dd/MM/yyyy"),row.EndDate?.ToString("dd/MM/yyyy"),row.PaymentStatus,row.Reason,row.Note}).ToList();
        rows.Add(["TỔNG CỘNG",null,null,null,null,report.Total,null,null,null,null,$"Đã lưu: {report.SavedCount}; mới: {report.NewCount}; thiếu dữ liệu: {report.MissingCount}"]);
        new RecordListExcelBUS().ExportXlsx(path,"PHỤ CẤP NHÂN VIÊN TOÀN CÔNG TY",$"Kỳ {report.Month:00}/{report.Year}",
            ["Mã PC","Mã NV","Nhân viên","Quy định","Dự án","Số tiền phụ cấp","Ngày bắt đầu","Ngày kết thúc","Trạng thái","Lý do","Ghi chú"],rows);
    }
}
