namespace BUS;

// Dùng chung cho các đường thêm mới WinForms, Web/API và nhập Excel.
public static class CreationPeriodValidation
{
    public static DateTime CurrentDate => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).Date;

    public static void Period(int month, int year, string label, DateTime? current_date = null)
    {
        if(month is <1 or >12 || year is <1753 or >9999)
            throw new ArgumentException($"{label}: tháng phải từ 1 đến 12, năm từ 1753 đến 9999.");
        DateTime current=current_date ?? CurrentDate;
        if(year>current.Year || (year==current.Year && month>current.Month))
            throw new ArgumentException($"{label} không được vượt tháng hiện tại ({current:MM/yyyy}). Chỉ thêm tháng hiện tại hoặc tháng trước.");
    }

    public static void Day(DateTime date, string label)
    {
        Period(date.Month,date.Year,label);
    }
}
