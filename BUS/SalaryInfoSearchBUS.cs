using System.Collections;
using System.Globalization;
using DAO;
using static DAO.SalaryFilterFieldType;

namespace BUS;

// Cấu hình riêng theo bảng; các trường được phép lọc không lấy từ đầu vào tùy ý.
public static class SalaryInfoSearchBUS
{
    public const string NoProject="#KHONG_DU_AN#";
    public static IReadOnlyList<SalaryFilterField> Fields<T>() => typeof(T).Name switch
    {
        nameof(MonthlyAttendance)=>[
            new("Id","Mã công tháng",Text,"VD: CCT001"),new("EmployeeId","Nhân viên",Items,DisplayName:"EmployeeName"),
            new("Month","Tháng",Month),new("Year","Năm",Year,"VD: 2026"),
            new("StandardWorkDays","Công chuẩn",NumberRange,"VD: 26",Maximum:31),new("ActualWorkDays","Ngày đi làm",NumberRange,"VD: 25",Maximum:31),
            new("PaidLeaveDays","Nghỉ hưởng lương",NumberRange,"VD: 1",Maximum:31),new("UnpaidLeaveDays","Nghỉ không lương",NumberRange,"VD: 2",Maximum:31),
            new("ApprovedLeaveDays","Nghỉ có phép",NumberRange,"VD: 1",Maximum:31),new("UnapprovedLeaveDays","Nghỉ không phép",NumberRange,"VD: 1",Maximum:31),
            new("OvertimeHours","Giờ tăng ca",NumberRange,"VD: 4,5",Maximum:744),new("PayrollWorkDays","Công tính lương",NumberRange,"VD: 26",Maximum:31)],
        nameof(EmployeeAllowance)=>[
            new("Id","Mã phụ cấp",Text,"VD: PCNV001"),new("EmployeeId","Nhân viên",Items,DisplayName:"EmployeeName"),
            new("AllowanceRuleId","Quy định phụ cấp",Items,DisplayName:"RuleName"),new("ProjectId","Dự án",Items,DisplayName:"ProjectName"),
            new("PaymentStatus","Trạng thái chi trả",Items),new("AllowanceAmount","Tiền phụ cấp",NumberRange,"VD: 500.000"),
            new("StartDate","Ngày bắt đầu",DateRange),new("EndDate","Ngày kết thúc",DateRange),new("Reason","Lý do",Text,"VD: thâm niên")],
        nameof(EmployeeReward)=>[
            new("Id","Mã khen thưởng",Text,"VD: KT001"),new("EmployeeId","Nhân viên",Items,DisplayName:"EmployeeName"),
            new("RewardRuleId","Quy định thưởng",Items,DisplayName:"RuleName"),new("ProjectId","Dự án",Items,DisplayName:"ProjectName"),
            new("PaymentStatus","Trạng thái chi trả",Items),new("RewardAmount","Tiền thưởng",NumberRange,"VD: 1.000.000"),
            new("RewardDate","Ngày thưởng",DateRange),new("Reason","Lý do",Text,"VD: Quốc khánh")],
        nameof(SeniorityAllowanceRule)=>[
            new("Id","Mã quy định",Text,"VD: QDPC001"),new("Name","Tên quy định",Items),
            new("AllowanceAmount","Mức phụ cấp",NumberRange,"VD: 500.000"),new("MinimumWorkDays","Công tối thiểu",NumberRange,"VD: 20",Maximum:999.99m),
            new("EligibilityCondition","Điều kiện hưởng",Text,"VD: 5 năm"),new("Description","Mô tả",Text,"VD: thâm niên")],
        nameof(RewardRule)=>[
            new("Id","Mã quy định",Text,"VD: QDT001"),new("Name","Tên quy định",Items),
            new("RewardAmount","Mức thưởng",NumberRange,"VD: 1.000.000"),new("MinimumWorkDays","Công tối thiểu",NumberRange,"VD: 20",Maximum:999.99m),
            new("EffectiveDate","Ngày hiệu lực",DateRange),new("RewardCondition","Điều kiện thưởng",Text,"VD: chuyên cần"),new("Description","Mô tả",Text,"VD: lễ")],
        nameof(PenaltyRule)=>[
            new("Id","Mã quy định",Text,"VD: QDP001"),new("Name","Tên quy định",Items),
            new("PenaltyAmount","Mức phạt",NumberRange,"VD: 100.000"),new("EffectiveDate","Ngày hiệu lực",DateRange),new("Description","Lý do / mô tả",Text,"VD: đi trễ")],
        nameof(PenaltyInfo)=>[
            new("Id","Mã bảng lương",Text,"VD: BL001"),new("EmployeeId","Nhân viên",Items,DisplayName:"EmployeeName"),
            new("Month","Tháng",Month),new("Year","Năm",Year,"VD: 2026"),
            new("PenaltyRuleId","Quy định phạt",Items,DisplayName:"RuleName"),
            new("PenaltyAmount","Tiền phạt",NumberRange,"VD: 100.000"),new("Reason","Lý do",Text,"VD: đi trễ"),
            new("Status","Trạng thái bảng lương",Items)],
        _=>throw new ArgumentException("Bảng chưa có cấu hình tìm kiếm nâng cao.")
    };

    public static List<T> Search<T>(ArrayList source,SalaryInfoSearchFilter filter,string quick="")
    {
        ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(filter);
        var settings=Fields<T>().ToDictionary(t=>t.Id);
        var conditions=new List<Func<T,bool>>();var period=new List<Func<T,bool>>();
        foreach(var condition in filter.Conditions)
        {
            if(!settings.TryGetValue(condition.Field,out var field))throw new ArgumentException("Trường lọc không thuộc bảng đang tìm.");
            var property=typeof(T).GetProperty(field.Id)!;
            string text_value=condition.Text.Trim();
            switch(field.Type)
            {
                case Text:
                case Items:
                    if(text_value.Length==0)continue;
                    conditions.Add(item=>
                    {
                        string value=property.GetValue(item)?.ToString() ?? "";
                        if(field.Id=="ProjectId" && text_value==NoProject)return string.IsNullOrWhiteSpace(value);
                        return field.Type==Items ? string.Equals(value,text_value,StringComparison.OrdinalIgnoreCase)
                            : value.Contains(text_value,StringComparison.OrdinalIgnoreCase);
                    });break;
                case Month:
                case Year:
                    if(text_value.Length==0)continue;
                    if(!int.TryParse(text_value,NumberStyles.None,CultureInfo.InvariantCulture,out int number)
                        || (field.Type==Month ? number is <1 or >12 : number is <1753 or >9999))
                        throw new ArgumentException(field.Label+" không hợp lệ.");
                    period.Add(item=>(int)property.GetValue(item)! == number);break;
                case NumberRange:
                    if(condition.From is decimal from)SalaryValidation.Number(from,field.Label+" từ",field.Maximum);
                    if(condition.To is decimal to)SalaryValidation.Number(to,field.Label+" đến",field.Maximum);
                    if(condition.From>condition.To)throw new ArgumentException(field.Label+": cận từ không được lớn hơn cận đến.");
                    if(!condition.From.HasValue&&!condition.To.HasValue)continue;
                    conditions.Add(item=>
                    {
                        decimal value=(decimal)property.GetValue(item)!;
                        return (!condition.From.HasValue||value>=condition.From)&&(!condition.To.HasValue||value<=condition.To);
                    });break;
                case DateRange:
                    if(condition.FromDate?.Date>condition.ToDate?.Date)throw new ArgumentException(field.Label+": từ ngày không được sau đến ngày.");
                    if(!condition.FromDate.HasValue&&!condition.ToDate.HasValue)continue;
                    conditions.Add(item=>property.GetValue(item) is DateTime date
                        &&(!condition.FromDate.HasValue||date.Date>=condition.FromDate.Value.Date)&&(!condition.ToDate.HasValue||date.Date<=condition.ToDate.Value.Date));break;
            }
        }
        // Tháng và năm cùng chỉ một kỳ, kể cả khi ghép OR với các tiêu chí khác.
        if(period.Count>0)conditions.Add(item=>period.All(d=>d(item)));
        if(filter.Negate&&conditions.Count==0)throw new ArgumentException("Chọn ít nhất một tiêu chí trước khi loại trừ.");
        var properties=settings.Keys.Concat(settings.Values.Select(t=>t.DisplayName).OfType<string>()).Distinct()
            .Select(id=>typeof(T).GetProperty(id)!).ToArray();
        string keyword=quick.Trim();
        return source.OfType<T>().Where(item=>
        {
            bool matches=conditions.Count==0||(filter.MatchAny?conditions.Any(d=>d(item)):conditions.All(d=>d(item)));
            if(filter.Negate)matches=!matches;
            if(!matches||keyword.Length==0)return matches;
            string text=string.Join(" ",properties.Select(p=>p.GetValue(item) is DateTime date?date.ToString("dd/MM/yyyy"):p.GetValue(item)?.ToString()));
            if(item is MonthlyAttendance attendance_service)text+=$" {attendance_service.Month:00}/{attendance_service.Year}";
            return text.Contains(keyword,StringComparison.OrdinalIgnoreCase);
        }).ToList();
    }
}
