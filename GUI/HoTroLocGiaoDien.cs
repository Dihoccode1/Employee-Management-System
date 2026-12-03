using DAO;

namespace GUI;

internal static class HoTroLocGiaoDien
{
    public static ComboBox TaoDanhSach()
    {
        var o=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,BindingContext=new BindingContext(),DropDownWidth=400};
        Nap(o,[]);return o;
    }
    public static string GiaTri(ComboBox o)=>o.SelectedValue as string ?? "";
    public static void Nap(ComboBox o,IEnumerable<string> nguon)
    {
        string cu=GiaTri(o);
        var ds=nguon.Select(s=>s.Trim()).Where(s=>s.Length>0).Append(cu).Where(s=>s.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        o.DisplayMember=nameof(MucTraCuu.Ten);o.ValueMember=nameof(MucTraCuu.Ma);
        o.DataSource=new List<MucTraCuu> {new() {Ma="",Ten="Tất cả"}}.Concat(ds.Select(s=>new MucTraCuu {Ma=s,Ten=s})).ToList();
        o.SelectedValue=cu;
    }
    public static void NapTraCuu(ComboBox o,IEnumerable<MucTraCuu> nguon)
    {
        string cu=GiaTri(o);var da_chon=o.SelectedItem as MucTraCuu;
        var ds=nguon.GroupBy(m=>m.Ma,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).OrderBy(m=>m.Ten).ToList();
        if(cu.Length>0&&!ds.Any(m=>m.Ma==cu))ds.Add(da_chon ?? new() {Ma=cu,Ten=cu});
        o.DisplayMember=nameof(MucTraCuu.Ten);o.ValueMember=nameof(MucTraCuu.Ma);
        o.DataSource=new List<MucTraCuu> {new() {Ma="",Ten="Tất cả"}}.Concat(ds).ToList();o.SelectedValue=cu;
    }
    public static void DatVaoKhung(TableLayoutPanel ngoai,KhungTimKiemNangCao khung,Label ket_qua)
    {
        ngoai.Controls.Clear();ngoai.RowStyles.Clear();ngoai.ColumnStyles.Clear();ngoai.ColumnCount=1;ngoai.RowCount=2;ngoai.Padding=Padding.Empty;
        ngoai.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        ngoai.RowStyles.Add(new RowStyle(SizeType.Percent,100));ngoai.RowStyles.Add(new RowStyle(SizeType.Absolute,22));
        ngoai.Controls.Add(khung,0,0);ngoai.Controls.Add(ket_qua,0,1);
    }
}
