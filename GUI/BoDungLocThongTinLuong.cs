using BUS;
using DAO;

namespace GUI;

// Dựng ô lọc theo đúng cấu hình của bảng; nghiệp vụ lọc và kiểm tra nằm ở BUS.
internal sealed class BoDungLocThongTinLuong<T>
{
    private readonly IReadOnlyList<TruongLocLuong> cac_truong=TimKiemThongTinLuongBUS.CacTruong<T>();
    private readonly Dictionary<string,Control> cac_o=[];
    private readonly Dictionary<string,Control> cac_o_den=[];

    public BoDungLocThongTinLuong(KhungTimKiemNangCao khung)
    {
        khung.GoiYVanBan="Tìm kiếm nâng cao";
        foreach(var t in cac_truong)
        {
            Control o;
            switch(t.Kieu)
            {
                case KieuTruongLocLuong.DanhSach:
                case KieuTruongLocLuong.Thang:
                    var chon=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,BindingContext=new BindingContext(),DropDownWidth=450};
                    GanLuaChon(chon,[new() {Ma="",Ten="Tất cả"}]);
                    if(t.Kieu==KieuTruongLocLuong.Thang)
                        GanLuaChon(chon,[new() {Ma="",Ten="Tất cả tháng"},..Enumerable.Range(1,12).Select(n=>new MucTraCuu {Ma=n.ToString(),Ten="Tháng "+n})]);
                    o=chon;break;
                case KieuTruongLocLuong.KhoangNgay:
                    o=Ngay();cac_o_den[t.Ma]=Ngay();break;
                default:o=new TextBox {PlaceholderText=t.ViDu};break;
            }
            cac_o[t.Ma]=o;o.Name="Loc"+t.Ma;
            if(t.Kieu is KieuTruongLocLuong.KhoangSo or KieuTruongLocLuong.KhoangNgay)
            {
                if(t.Kieu==KieuTruongLocLuong.KhoangSo)
                {
                    ((TextBox)o).PlaceholderText="Từ; "+t.ViDu;
                    cac_o_den[t.Ma]=new TextBox {PlaceholderText="Đến; "+t.ViDu};
                }
                o.Name+="Tu";cac_o_den[t.Ma].Name="Loc"+t.Ma+"Den";
                khung.ThemTruong(t.Nhan+" từ/đến:",KhungTimKiemNangCao.TaoKhoang(o,cac_o_den[t.Ma],"Khoang"+t.Ma));
            }
            else khung.ThemTruong(t.Nhan+":",o);
        }
    }

    private static DateTimePicker Ngay()=>new() {Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy",ShowCheckBox=true,Checked=false};
    private static void GanLuaChon(ComboBox o,List<MucTraCuu> ds)
    {
        o.DisplayMember=nameof(MucTraCuu.Ten);o.ValueMember=nameof(MucTraCuu.Ma);o.DataSource=ds;o.SelectedValue="";
    }

    public void NapLuaChon(IReadOnlyList<T> nguon)
    {
        foreach(var t in cac_truong.Where(t=>t.Kieu==KieuTruongLocLuong.DanhSach))
        {
            var o=(ComboBox)cac_o[t.Ma];string da_chon=o.SelectedValue as string ?? "";
            string ten_cu=(o.SelectedItem as MucTraCuu)?.Ten ?? da_chon;
            var gia_tri=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var ma_prop=typeof(T).GetProperty(t.Ma)!;
            var ten_prop=t.TenHienThi is null ? null : typeof(T).GetProperty(t.TenHienThi);
            foreach(var muc in nguon)
            {
                string ma=ma_prop.GetValue(muc)?.ToString()?.Trim() ?? "";
                if(ma.Length==0)continue;
                string ten=ten_prop?.GetValue(muc)?.ToString() ?? ma;
                gia_tri[ma]=ten==ma||ten.StartsWith(ma+" - ",StringComparison.OrdinalIgnoreCase)?ten:$"{ma} - {ten}";
            }
            if(t.Ma=="MaDuAn")gia_tri[TimKiemThongTinLuongBUS.KhongGanDuAn]="Không gắn dự án";
            if(da_chon.Length>0&&!gia_tri.ContainsKey(da_chon))gia_tri[da_chon]=ten_cu;
            GanLuaChon(o,[new() {Ma="",Ten="Tất cả"},..gia_tri.Select(p=>new MucTraCuu {Ma=p.Key,Ten=p.Value})]);
            o.SelectedValue=da_chon;
        }
    }

    public BoLocThongTinLuong Doc(bool khop_bat_ky,bool loai_tru)
    {
        var ds=new List<DieuKienLocThongTinLuong>();
        foreach(var t in cac_truong)
        {
            var o=cac_o[t.Ma];var dk=new DieuKienLocThongTinLuong {Truong=t.Ma};
            if(t.Kieu==KieuTruongLocLuong.KhoangSo)
                dk=dk with {Tu=KhungTimKiemNangCao.DocSo((TextBox)o,t.Nhan+" từ"),Den=KhungTimKiemNangCao.DocSo((TextBox)cac_o_den[t.Ma],t.Nhan+" đến")};
            else if(t.Kieu==KieuTruongLocLuong.KhoangNgay)
                dk=dk with {TuNgay=((DateTimePicker)o).Checked?((DateTimePicker)o).Value.Date:null,
                    DenNgay=((DateTimePicker)cac_o_den[t.Ma]).Checked?((DateTimePicker)cac_o_den[t.Ma]).Value.Date:null};
            else dk=dk with {VanBan=o is ComboBox chon?chon.SelectedValue as string ?? "":o.Text};
            ds.Add(dk);
        }
        return new() {CacDieuKien=ds,KhopBatKy=khop_bat_ky,LoaiTru=loai_tru};
    }
}
