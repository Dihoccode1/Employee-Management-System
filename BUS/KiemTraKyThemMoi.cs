namespace BUS;

// Dùng chung cho các đường thêm mới WinForms, Web/API và nhập Excel.
public static class KiemTraKyThemMoi
{
    public static DateTime NgayHienTai => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).Date;

    public static void Ky(int thang, int nam, string nhan, DateTime? ngay_hien_tai = null)
    {
        if(thang is <1 or >12 || nam is <1753 or >9999)
            throw new ArgumentException($"{nhan}: tháng phải từ 1 đến 12, năm từ 1753 đến 9999.");
        DateTime hien_tai=ngay_hien_tai ?? NgayHienTai;
        if(nam>hien_tai.Year || (nam==hien_tai.Year && thang>hien_tai.Month))
            throw new ArgumentException($"{nhan} không được vượt tháng hiện tại ({hien_tai:MM/yyyy}). Chỉ thêm tháng hiện tại hoặc tháng trước.");
    }

    public static void Ngay(DateTime ngay, string nhan)
    {
        Ky(ngay.Month,ngay.Year,nhan);
    }
}
