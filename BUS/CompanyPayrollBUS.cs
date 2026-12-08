using DAO;
using static BUS.SalaryValidation;

namespace BUS;

public sealed class CompanyPayrollBUS(CompanyPayrollDAO dao)
{
    public Task<List<Payroll>> GetPeriodAsync(int month,int year)
    {
        MonthRange(month,year);
        return dao.ReadPeriodAsync(month,year);
    }
    public Task<int> DeletePeriodAsync(int month,int year,IReadOnlyList<Payroll> expected)
    {
        MonthRange(month,year);
        ArgumentNullException.ThrowIfNull(expected);
        if(expected.Count==0)throw new InvalidOperationException("Kỳ này chưa có bảng lương để xóa.");
        if(expected.Any(item=>string.IsNullOrWhiteSpace(item.Id) || item.SalaryMonth!=month || item.SalaryYear!=year)
            || expected.Select(item=>item.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=expected.Count)
            throw new ArgumentException("Danh sách xác nhận phải là bảng lương đã lưu của đúng tháng/năm được chọn.");
        return dao.DeletePeriodAsync(month,year,expected);
    }

    public async Task<CompanyPayrollReport> PreviewAnnualAsync(int year)
    {
        MonthRange(1,year);
        return CalculateAnnual(year,await dao.LoadAnnualAsync(year));
    }

    public async Task<CompanyPayrollReport> PreviewQuarterAsync(int quarter,int year)
    {
        MonthRange(1,year);
        ValidateQuarter(quarter);
        return CalculateQuarter(quarter,year,await dao.LoadAnnualAsync(year));
    }

    public static CompanyPayrollReport CalculateAnnual(int year,CompanyPayrollInputs data)=>CalculateSummary(year,data,null);
    public static CompanyPayrollReport CalculateQuarter(int quarter,int year,CompanyPayrollInputs data)
    {
        ValidateQuarter(quarter);
        return CalculateSummary(year,data,quarter);
    }

    private static void ValidateQuarter(int quarter)
    {
        if(quarter is <1 or >4) throw new ArgumentException("Quý phải từ 1 đến 4.");
    }

    // Quý/năm chỉ cộng bảng lương tháng đã lưu, không tạo chứng từ lương trùng trong SQL.
    private static CompanyPayrollReport CalculateSummary(int year,CompanyPayrollInputs data,int? quarter)
    {
        MonthRange(1,year);
        int first_month=quarter is int selected ? (selected-1)*3+1 : 1;
        int month_count=quarter is null ? 12 : 3;
        var start=new DateTime(year,first_month,1);
        var end=new DateTime(year,first_month+month_count-1,DateTime.DaysInMonth(year,first_month+month_count-1));
        string period=quarter is int value ? $"Quý {value}/{year}" : $"Năm {year}";
        var saved=data.SavedPayrolls.Where(item=>item.SalaryYear==year && item.SalaryMonth>=first_month && item.SalaryMonth<first_month+month_count)
            .ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var projects=data.Projects.Where(item=>item.JoinedDate.Date<=end && item.StartDate.Date<=end && (item.EndDate is null || item.EndDate.Value.Date>=start))
            .ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var rows=new List<CompanyPayrollRow>();
        foreach(var employee in data.Employees.Where(item=>saved.Contains(item.Id) && item.HireDate.Date<=end)
            .OrderBy(item=>item.Id,StringComparer.OrdinalIgnoreCase))
        {
            employee.SynchronizeFullName();
            var employee_months=saved[employee.Id].Where(item=>MonthRange(item.SalaryMonth,item.SalaryYear).EndDate>=employee.HireDate.Date).ToList();
            if(employee_months.Count==0) continue;
            AnnualPayrollSummary? annual=null;string note;
            try
            {
                var summary=AnnualPayrollBUS.Summarize(employee_months,employee.Id,year,quarter);
                annual=summary.MonthCount>0?summary:null;
                note=annual is null?$"{period} chưa có bảng lương tháng nào được lưu.":
                    $"Tổng hợp {summary.MonthCount}/{month_count} tháng đã lưu: {string.Join(", ",summary.MonthlyPayrolls.Select(item=>item.SalaryMonth.ToString("00")))}. Không tính lại theo mức lương hiện tại.";
            }
            catch(InvalidOperationException error){note=error.Message;}
            rows.Add(new CompanyPayrollRow {AnnualSummary=annual,Payroll=annual?.MonthlyPayrolls.LastOrDefault(),IsSaved=annual is not null,
                EmployeeId=employee.Id,EmployeeName=$"{employee.Id} - {employee.FullName}",DepartmentName=employee.DepartmentName,SalaryYear=year,SalaryMonth=0,SummaryQuarter=quarter,
                Projects=string.Join("; ",projects[employee.Id].DistinctBy(item=>item.ProjectId,StringComparer.OrdinalIgnoreCase).Select(item=>$"{item.ProjectId} - {item.ProjectName}")),Note=note});
        }
        return new CompanyPayrollReport {Year=year,Month=0,IsAnnual=quarter is null,SummaryQuarter=quarter,Rows=rows};
    }
    public async Task<CompanyPayrollReport> PreviewAsync(int month,int year)
    {
        MonthRange(month,year);
        return Calculate(month,year,await dao.LoadAsync(month,year));
    }

    public async Task<CompanyPayrollReport> GetSavedAsync(int month,int year)
    {
        MonthRange(month,year);
        return ReadSaved(month,year,await dao.LoadSavedAsync(month,year));
    }

    public async Task<(CompanyPayrollReport Report,int Created)> SaveAsync(int month,int year)
    {
        CreationPeriodValidation.Period(month,year,"Kỳ bảng lương công ty");
        var report=await PreviewAsync(month,year);
        return await SaveCalculatedAsync(report);
    }

    public async Task<(CompanyPayrollReport Report,int Created)> SaveCalculatedAsync(CompanyPayrollReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        int month=report.Month,year=report.Year;
        if(report.IsSummary || !report.IsCalculated)
            throw new InvalidOperationException("Bấm Tính lương để lập bản tính tạm trước khi lưu.");
        CreationPeriodValidation.Period(month,year,"Kỳ bảng lương công ty");
        if(report.Rows.Count==0)
            throw new InvalidOperationException($"Kỳ {month:00}/{year} chưa có công tháng hoặc bảng lương để lập lương.");
        if(report.MissingCount>0)
            throw new InvalidOperationException($"Chưa lưu bảng lương kỳ {month:00}/{year}: còn {report.MissingCount} nhân viên chưa tính được lương. Nhấp đúp dòng nhân viên để xem nguyên nhân và bổ sung dữ liệu trước khi lưu lại.");
        if(report.Rows.Select(row=>row.EmployeeId).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=report.Rows.Count)
            throw new InvalidOperationException("Bản tính tạm bị trùng nhân viên. Hãy tính lương lại.");
        foreach(var row in report.Rows.Where(row=>!row.IsSaved))
        {
            var item=row.Payroll!;
            if(item.EmployeeId!=row.EmployeeId || item.SalaryMonth!=month || item.SalaryYear!=year
                || row.SalaryMonth!=month || row.SalaryYear!=year || !string.IsNullOrEmpty(item.Id))
                throw new InvalidOperationException("Bản tính tạm không đúng nhân viên hoặc kỳ lương. Hãy tính lương lại.");
            var work=item.SourceDetails?.MonthlyAttendance;
            if(work is null || work.EmployeeId!=item.EmployeeId || work.Month!=month || work.Year!=year
                || work.Id!=item.MonthlyAttendanceId || work.PayrollWorkDays!=item.WorkDays
                || item.NetSalary!=BangLuongBUS.CalculateEditedNetSalary(item,work.StandardWorkDays))
                throw new InvalidOperationException("Bản tính tạm thiếu nguồn công hoặc không khớp số tiền. Hãy tính lương lại.");
        }
        int created=await dao.SaveNewAsync(report);
        return (await GetSavedAsync(month,year),created);
    }

    public static CompanyPayrollReport Calculate(int month,int year,CompanyPayrollInputs data)=>CalculateCore(month,year,data,false);
    public static CompanyPayrollReport ReadSaved(int month,int year,CompanyPayrollInputs data)=>CalculateCore(month,year,data,true);

    private static CompanyPayrollReport CalculateCore(int month,int year,CompanyPayrollInputs data,bool saved_only)
    {
        var (start,end)=MonthRange(month,year);
        var attendance=data.Attendance.Where(item=>item.Month==month && item.Year==year).ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var saved=data.SavedPayrolls.Where(item=>item.SalaryMonth==month && item.SalaryYear==year).ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var allowances=data.Allowances.Where(item=>item.StartDate.Date<=end && (item.EndDate is null || item.EndDate.Value.Date>=start)).ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var rewards=data.Rewards.Where(item=>item.RewardDate.Date>=start && item.RewardDate.Date<=end).ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var projects=data.Projects.Where(item=>item.JoinedDate.Date<=end && item.StartDate.Date<=end && (item.EndDate is null || item.EndDate.Value.Date>=start))
            .ToLookup(item=>item.EmployeeId,StringComparer.OrdinalIgnoreCase);
        var rows=new List<CompanyPayrollRow>();
        // Chỉ sau khi bấm tính mới thêm dòng trống cho người đang làm việc nhưng thiếu công tháng.
        foreach(var employee in data.Employees.Where(item=>item.HireDate.Date<=end
            && (saved.Contains(item.Id) || !saved_only && (item.IsActive || attendance.Contains(item.Id))))
            .OrderBy(item=>item.Id,StringComparer.OrdinalIgnoreCase))
        {
            employee.SynchronizeFullName();
            var links=projects[employee.Id].DistinctBy(item=>item.ProjectId,StringComparer.OrdinalIgnoreCase).ToList();
            string project_text=string.Join("; ",links.Select(item=>$"{item.ProjectId} - {item.ProjectName}"));
            Payroll? payroll=null;
            bool is_saved=false;
            string note="";
            var new_allowances=new List<EmployeeAllowance>();
            var new_rewards=new List<EmployeeReward>();
            try
            {
                if(saved[employee.Id].Count()>1) throw new InvalidOperationException("Trùng bảng lương nhân viên trong kỳ; cần xử lý dữ liệu trùng.");
                payroll=saved[employee.Id].SingleOrDefault();
                if(payroll is not null) { is_saved=true; note="Đã lưu; giữ nguyên số tiền và trạng thái."; }
                else
                {
                    if(attendance[employee.Id].Count()>1) throw new InvalidOperationException("Trùng bản công tháng của nhân viên.");
                    var work=attendance[employee.Id].SingleOrDefault()
                        ?? throw new InvalidOperationException($"Chưa có công tháng {month:00}/{year}.");
                    if(work.StandardWorkDays<=0) throw new InvalidOperationException("Ngày công chuẩn phải lớn hơn 0.");
                    Number(work.PayrollWorkDays,"Công tính lương",366);
                    var position=data.Positions.FirstOrDefault(item=>item.Id==employee.PositionId);
                    var profile=new PayrollEmployeeProfile { EmployeeId=employee.Id,EmployeeName=employee.FullName,HireDate=employee.HireDate,
                        BaseSalary=employee.CurrentBaseSalary,PositionId=employee.PositionId??"",PositionName=employee.PositionName,
                        StandardPositionAllowance=position?.AllowanceAmount??0,IsActive=employee.IsActive };
                    var existing_allowances=allowances[employee.Id].ToList();
                    var existing_rewards=rewards[employee.Id].ToList();
                    var evaluated=PayrollRuleEvaluationBUS.Evaluate(profile,work,data.AllowanceRules,data.RewardRules,existing_allowances,existing_rewards);
                    new_allowances.AddRange(evaluated.Allowances);
                    new_rewards.AddRange(evaluated.Rewards);
                    // Chỉ xét dự án có quan hệ thành viên/phân công thực tế, không dùng ngân sách làm tiền thưởng.
                    foreach(var project in links)
                    {
                        var joined=new[]{start,project.JoinedDate.Date,project.StartDate.Date}.Max();
                        if(!existing_allowances.Any(item=>item.ProjectId==project.ProjectId))
                            foreach(var rule in data.AllowanceRules.Where(rule=>rule.IsProjectAllowance && work.ActualWorkDays>=rule.MinimumWorkDays))
                                new_allowances.Add(new EmployeeAllowance { EmployeeId=employee.Id,ProjectId=project.ProjectId,ProjectName=project.ProjectName,
                                    AllowanceRuleId=rule.Id,RuleName=rule.Name,AllowanceAmount=rule.AllowanceAmount,StartDate=joined,EndDate=end,
                                    PaymentStatus="Chờ chi trả",Reason=$"{rule.Name}; tham gia {project.ProjectId}; kỳ {month:00}/{year}." });
                        // Thưởng hoàn thành chỉ phát sinh đúng tháng kết thúc dự án, tránh thưởng lặp hằng tháng.
                        if(project.Status.Trim().Equals("Hoàn thành",StringComparison.OrdinalIgnoreCase) && project.EndDate?.Date>=start
                            && project.EndDate.Value.Date<=end && !existing_rewards.Any(item=>item.ProjectId==project.ProjectId))
                            foreach(var rule in data.RewardRules.Where(rule=>rule.RewardKind=="PROJECT" && rule.EffectiveDate.Date<=project.EndDate.Value.Date && work.ActualWorkDays>=rule.MinimumWorkDays))
                                new_rewards.Add(new EmployeeReward { EmployeeId=employee.Id,ProjectId=project.ProjectId,ProjectName=project.ProjectName,
                                    RewardRuleId=rule.Id,RuleName=rule.Name,RewardAmount=rule.RewardAmount,RewardDate=project.EndDate.Value.Date,
                                    PaymentStatus="Chờ chi trả",Reason=$"{rule.Name}; hoàn thành {project.ProjectId}; kỳ {month:00}/{year}." });
                    }
                    var all_allowances=existing_allowances.Concat(new_allowances).ToList();
                    var all_rewards=existing_rewards.Concat(new_rewards).ToList();
                    decimal seniority=all_allowances.Where(item=>item.ProjectId is null).Sum(item=>item.AllowanceAmount);
                    decimal project_allowance=all_allowances.Where(item=>item.ProjectId is not null).Sum(item=>item.AllowanceAmount);
                    decimal holiday=all_rewards.Where(item=>item.ProjectId is null).Sum(item=>item.RewardAmount);
                    decimal project_bonus=all_rewards.Where(item=>item.ProjectId is not null).Sum(item=>item.RewardAmount);
                    decimal net=Round(profile.BaseSalary*work.PayrollWorkDays/work.StandardWorkDays+profile.StandardPositionAllowance+seniority+project_allowance+holiday+project_bonus);
                    foreach(decimal amount in new[]{profile.BaseSalary,profile.StandardPositionAllowance,seniority,project_allowance,holiday,project_bonus,net}) Number(amount,"Số tiền bảng lương",MaximumMoney);
                    payroll=new Payroll { EmployeeId=employee.Id,EmployeeName=$"{employee.Id} - {employee.FullName}",MonthlyAttendanceId=work.Id,
                        SalaryMonth=month,SalaryYear=year,SalaryQuarter=(month-1)/3+1,WorkDays=work.PayrollWorkDays,BaseSalary=profile.BaseSalary,
                        PositionAllowance=profile.StandardPositionAllowance,SeniorityAllowance=seniority,ProjectAllowance=project_allowance,
                        HolidayBonus=holiday,ProjectBonus=project_bonus,NetSalary=net,Status="Chờ chi trả",
                        PositionAllowanceReason=profile.PositionName,SourceDetails=new PayrollSourceDetails { EmployeeProfile=profile,MonthlyAttendance=work,Allowance=all_allowances,Rewards=all_rewards } };
                    note="Chưa lưu; đã tổng hợp công, dự án, phụ cấp và thưởng của nhân viên.";
                }
            }
            catch(Exception error) when(error is ArgumentException or InvalidOperationException or OverflowException)
            { payroll=null;is_saved=false;note=error.Message;new_allowances.Clear();new_rewards.Clear(); }
            rows.Add(new CompanyPayrollRow { Payroll=payroll,IsSaved=is_saved,
                MissingMonthlyAttendance=!saved.Contains(employee.Id) && !attendance.Contains(employee.Id),
                EmployeeId=employee.Id,EmployeeName=$"{employee.Id} - {employee.FullName}",
                DepartmentName=employee.DepartmentName,Projects=project_text,Note=note,SalaryMonth=month,SalaryYear=year,NewAllowances=new_allowances,NewRewards=new_rewards });
        }
        var report=new CompanyPayrollReport {Month=month,Year=year,Rows=rows,IsCalculated=!saved_only};
        if(!saved_only && !string.IsNullOrEmpty(data.NextPayrollId)) AssignPreviewIds(report,data.NextPayrollId,data.SavedPayrolls);
        return report;
    }

    // Mã xem trước chỉ gắn vào dòng giao diện, không đổi Payroll.Id hoặc tiêu thụ sequence SQL.
    private static void AssignPreviewIds(CompanyPayrollReport report,string next_id,IReadOnlyList<Payroll> saved)
    {
        if(!next_id.StartsWith("BL",StringComparison.Ordinal)
            || !long.TryParse(next_id.AsSpan(2),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out long number)
            || number<1) throw new InvalidOperationException("Mã bảng lương kế tiếp không hợp lệ.");
        var used=saved.Select(item=>item.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var drafts=report.Rows.Where(row=>!row.IsSaved).OrderBy(row=>row.EmployeeId,StringComparer.OrdinalIgnoreCase).ToList();
        for(int index=0;index<drafts.Count;index++)
        {
            string candidate;
            do
            {
                candidate="BL"+number.ToString("D3",System.Globalization.CultureInfo.InvariantCulture);
                if(used.Contains(candidate)) number=checked(number+1);
                else break;
            } while(true);
            drafts[index].PreviewId=candidate;
            used.Add(candidate);
            if(index<drafts.Count-1) number=checked(number+1);
        }
    }

    public void ExportExcel(string file_path,CompanyPayrollReport report)
    {
        if(report.IsSummary)
        {
            string unit=report.IsQuarterly?"quý":"năm";
            string period=report.IsQuarterly?$"Quý {report.Quarter}/{report.Year}":$"Năm {report.Year}";
            var annual_rows=report.Rows.Select(row=>new object?[]{row.EmployeeId,row.EmployeeName,row.DepartmentName,row.SalaryYear,row.MonthCount,
                row.WorkDays,row.BaseSalary,row.HolidayBonus,row.ProjectBonus,row.SeniorityAllowance,row.ProjectAllowance,row.PositionAllowance,row.Penalty,row.NetSalary,row.Status,row.Note}).ToList();
            annual_rows.Add(["TỔNG CỘNG",$"{report.Rows.Count} nhân viên",null,report.Year,null,report.Rows.Sum(row=>row.WorkDays??0),report.Rows.Sum(row=>row.BaseSalary??0),
                report.Rows.Sum(row=>row.HolidayBonus??0),report.Rows.Sum(row=>row.ProjectBonus??0),report.Rows.Sum(row=>row.SeniorityAllowance??0),
                report.Rows.Sum(row=>row.ProjectAllowance??0),report.Rows.Sum(row=>row.PositionAllowance??0),report.Rows.Sum(row=>row.Penalty??0),report.TotalNetSalary,null,
                $"Có lương tháng: {report.SavedCount}; chưa có lương: {report.MissingCount}"]);
            new RecordListExcelBUS().ExportXlsx(file_path,$"BẢNG LƯƠNG {unit.ToUpperInvariant()} TOÀN CÔNG TY",$"{period} — cộng đúng các bảng lương tháng đã lưu",
                ["Mã NV","Nhân viên","Phòng ban","Năm","Số tháng đã có lương",$"Ngày công {unit}",$"Lương theo công {unit}","Thưởng lễ/Tết","Thưởng dự án","PC thâm niên","PC dự án","PC chức vụ","Tiền phạt",$"Thực nhận {unit}","Trạng thái","Ghi chú"],annual_rows);
            return;
        }
        var rows=report.Rows.Select(row=>new object?[]{row.Id,row.EmployeeId,row.EmployeeName,row.DepartmentName,row.SalaryMonth,row.SalaryYear,row.SalaryQuarter,
            row.WorkDays,row.BaseSalary,row.HolidayBonus,row.ProjectBonus,row.SeniorityAllowance,row.ProjectAllowance,row.PositionAllowance,row.Penalty,row.NetSalary,row.Status,row.Projects,row.Note}).ToList();
        rows.Add(["TỔNG CỘNG",null,$"{report.Rows.Count} nhân viên",null,report.Month,report.Year,report.Quarter,
            report.Rows.Sum(row=>row.WorkDays??0),report.Rows.Sum(row=>row.BaseSalary??0),report.Rows.Sum(row=>row.HolidayBonus??0),report.Rows.Sum(row=>row.ProjectBonus??0),
            report.Rows.Sum(row=>row.SeniorityAllowance??0),report.Rows.Sum(row=>row.ProjectAllowance??0),report.Rows.Sum(row=>row.PositionAllowance??0),
            report.Rows.Sum(row=>row.Penalty??0),report.TotalNetSalary,null,null,$"Đã lưu: {report.SavedCount}; chưa lưu: {report.UnsavedCount}; trong đó thiếu dữ liệu: {report.MissingCount}"]);
        new RecordListExcelBUS().ExportXlsx(file_path,"BẢNG LƯƠNG TOÀN CÔNG TY",$"Kỳ {report.Month:00}/{report.Year} - Quý {report.Quarter}",
            ["Mã BL","Mã NV","Nhân viên","Phòng ban","Tháng","Năm","Quý","Ngày công","Lương cơ bản","Thưởng lễ/Tết","Thưởng dự án","PC thâm niên","PC dự án","PC chức vụ","Tiền phạt","Thực nhận","Trạng thái","Dự án tham gia","Ghi chú"],rows);
    }
}
