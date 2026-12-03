using System.Text.RegularExpressions;
using BUS;
using DAO;
using Microsoft.Data.SqlClient;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuBoSungLyDoPhat
{
    public static async Task ThucHienAsync(string chuoi_ket_noi, string goc)
    {
        var ket_noi = new MyConnection(chuoi_ket_noi);
        var cong_dao = new ChamCongThangDAO(ket_noi);
        var cham_cong_dao = new ChamCongDAO(ket_noi);
        var luong_dao = new BangLuongDAO(ket_noi);
        var trang_thai_dao = new TrangThaiChamCongDAO(ket_noi);
        string ma_trang_thai = await trang_thai_dao.LuuAsync("", "Nghỉ không phép", "Kiểm tra bổ sung lý do");
        var nhan_vien_them = new List<string>();
        // Dành riêng BL004 cho tình huống mẫu; các fixture tự sinh dùng từ BL005 trở đi.
        using (var cn = new SqlConnection(chuoi_ket_noi))
        {
            await cn.OpenAsync();
            using var lenh = new SqlCommand("""
                IF (SELECT COALESCE(CONVERT(bigint,current_value),0) FROM sys.sequences WHERE object_id=OBJECT_ID(N'dbo.Payroll_KeySequence')) < 4
                    ALTER SEQUENCE dbo.Payroll_KeySequence RESTART WITH 5;
                INSERT dbo.Employees (Employee_ID,FullName,HireDate,CurrentBaseSalary)
                OUTPUT INSERTED.Employee_ID
                SELECT v.Ma,N'Nhân viên kiểm thử phạt','20260101',10000000
                FROM (VALUES ('NV002'),('NV003')) v(Ma)
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Employees e WHERE e.Employee_ID=v.Ma);
                """, cn);
            using var doc = await lenh.ExecuteReaderAsync();
            while (await doc.ReadAsync()) nhan_vien_them.Add(doc.GetString(0));
        }
        var cac_ma_cong = new List<string>();
        var cac_ma_ngay = new List<string>();
        var cac_ma_luong = new List<string>();
        async Task<string> Tao(string nv,int thang,int nam,decimal phat,int so_ngay,int so_ngay_thuc,string ly_do="",bool co_nguon=false)
        {
            string cong = await cong_dao.LuuAsync(new() { MaNhanVien=nv,Thang=thang,Nam=nam,NgayCongChuan=26,NgayDiLam=26-so_ngay,
                NgayCongTinhLuong=26-so_ngay,NgayNghiKhongPhep=so_ngay });
            cac_ma_cong.Add(cong);
            for(int i=0;i<so_ngay_thuc;i++) cac_ma_ngay.Add(await cham_cong_dao.LuuAsync(new()
            {
                MaNhanVien=nv,MaTrangThaiChamCong=ma_trang_thai,NgayLamViec=new(nam,thang,10+i),GioVao=TimeSpan.Zero,GioRa=TimeSpan.Zero
            }));
            string ma=luong_dao.Them(new() { MaNhanVien=nv,MaChamCongThang=cong,ThangLuong=thang,NamLuong=nam,QuyLuong=(thang-1)/3+1,
                NgayCong=26-so_ngay,LuongCoBan=10000000,TienPhat=phat,LuongThucNhan=10000000-phat,TrangThai="Chờ chi trả",LyDoPhat=ly_do,
                NguonChiTiet=co_nguon ? new() : null });
            cac_ma_luong.Add(ma); return ma;
        }
        string khop=await Tao("NV001",9,2026,200000,2,2);
        string da_co=await Tao("NV001",10,2026,100000,1,1,"Biên bản đã nhập, giữ nguyên");
        string da_luu_nguon=await Tao("NV001",11,2026,100000,1,1,co_nguon:true);
        string sai_tien=await Tao("NV003",9,2026,150000,1,1);
        string thieu_ngay=await Tao("NV003",10,2026,100000,1,0);
        string ngoai_ky=await Tao("NV003",11,2027,100000,1,1);
        string cong_mau=await cong_dao.LuuAsync(new() { MaNhanVien="NV002",Thang=11,Nam=2026,NgayCongChuan=25,NgayDiLam=25,NgayCongTinhLuong=25 });
        cac_ma_cong.Add(cong_mau);
        using(var cn=new SqlConnection(chuoi_ket_noi))
        {
            await cn.OpenAsync();
            using var lenh=new SqlCommand("""
                INSERT dbo.Payroll (Payroll_ID,Employee_ID,MonthlyAttendance_ID,SalaryMonth,SalaryYear,SalaryQuarter,WorkDays,
                    HolidayBonus,ProjectBonus,PositionAllowance,SeniorityAllowance,ProjectAllowance,Penalty,BaseSalary,NetSalary,Status)
                VALUES ('BL004','NV002',@Cong,11,2026,4,25,0,0,0,0,0,100000,10000000,9900000,N'Chờ chi trả');
                """,cn);
            lenh.Parameters.AddWithValue("@Cong",cong_mau); await lenh.ExecuteNonQueryAsync();
        }
        cac_ma_luong.Add("BL004");
        var truoc=(await luong_dao.DocDanhSachAsync()).ToDictionary(x=>x.Ma);
        string kich_ban=await File.ReadAllTextAsync(Path.Combine(goc,"co_so_du_lieu","16_BoSungLyDoPhatMau.sql"));
        kich_ban=kich_ban.Replace("HumanResourceManagement",new SqlConnectionStringBuilder(chuoi_ket_noi).InitialCatalog);
        for(int lan=0;lan<2;lan++)
        {
            using var cn=new SqlConnection(chuoi_ket_noi); await cn.OpenAsync();
            foreach(string lo in Regex.Split(kich_ban,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase))
            {
                if(string.IsNullOrWhiteSpace(lo)) continue;
                using var lenh=new SqlCommand(lo,cn); await lenh.ExecuteNonQueryAsync();
            }
        }
        var sau=(await luong_dao.DocDanhSachAsync()).ToDictionary(x=>x.Ma);
        ChuongTrinh.XacNhan(sau[khop].LyDoPhat.Contains("2 ngày") && sau[khop].LyDoPhat.Contains("10/09/2026")
            && sau[khop].LyDoPhat.Contains("11/09/2026") && sau[khop].QuyDinhPhat?.Ten=="Nghỉ không phép",
            "Lý do có đúng số ngày, ngày nghỉ và quy định tương ứng với dữ liệu mẫu.");
        ChuongTrinh.XacNhan(sau["BL004"].LyDoPhat.Contains("minh họa bổ sung") && sau["BL004"].QuyDinhPhat?.Ten=="Không tuân thủ nội quy",
            "Khoản nhập tay được đánh dấu rõ là tình huống minh họa, không bịa căn cứ chấm công.");
        foreach(string ma in new[]{da_luu_nguon,sai_tien,thieu_ngay,ngoai_ky})
            ChuongTrinh.XacNhan(sau[ma].LyDoPhat=="" && sau[ma].MaQuyDinhPhat is null,"Không suy đoán cho bản ghi thiếu hoặc lệch căn cứ.");
        ChuongTrinh.XacNhan(sau[da_co].LyDoPhat==truoc[da_co].LyDoPhat && sau.Values.All(x=>x.TienPhat==truoc[x.Ma].TienPhat && x.LuongThucNhan==truoc[x.Ma].LuongThucNhan),
            "Giữ lý do đã nhập và toàn bộ tiền phạt/lương thực nhận.");
        foreach(string ma in cac_ma_luong) await new BangLuongBUS(luong_dao,cong_dao,new DuLieuTinhLuongDAO(ket_noi)).XoaAsync(ma);
        foreach(string ma in cac_ma_ngay) await cham_cong_dao.XoaAsync(ma);
        foreach(string ma in cac_ma_cong) await cong_dao.XoaAsync(ma);
        await trang_thai_dao.XoaAsync(ma_trang_thai);
        foreach (string ma in nhan_vien_them) await new NhanVienDAO(ket_noi).XoaAsync(ma);
        Console.WriteLine("PASS SQL: bổ sung lý do mẫu, đối chiếu căn cứ, giữ tiền/lý do cũ và chạy lại không trùng.");
    }
}
