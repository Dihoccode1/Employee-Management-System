using System.Globalization;
using DAO;

namespace GUI;

internal sealed class HopThoaiChiTietKhoanNhanVien : Form
{
    private static readonly CultureInfo van_hoa=CultureInfo.GetCultureInfo("vi-VN");
    private readonly DataGridView bang=new()
    {
        Name="NoiDungChiTietKhoan",Dock=DockStyle.Fill,ReadOnly=true,RowHeadersVisible=false,ColumnHeadersVisible=false,
        AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToOrderColumns=false,
        AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
        SelectionMode=DataGridViewSelectionMode.CellSelect,MultiSelect=false,
        ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableWithoutHeaderText,
        DefaultCellStyle=new DataGridViewCellStyle {WrapMode=DataGridViewTriState.True,Padding=new Padding(8),BackColor=Color.White},
        AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle {BackColor=Color.FromArgb(246,249,251)}
    };

    public HopThoaiChiTietKhoanNhanVien(PhuCapNhanVien muc,QuyDinhPhuCapThamNien? quy_dinh)
        : this("Chi tiết phụ cấp",muc.Ma,muc.TenNhanVien,muc.SoTienPhuCap)
    {
        Nhom("THÔNG TIN PHỤ CẤP");
        Dong("Mã phụ cấp",muc.Ma);
        NhanVien(muc.MaNhanVien,muc.TenNhanVien);
        Dong("Loại khoản",muc.MaDuAn is null ? "Phụ cấp theo quy định (không gắn dự án)" : "Phụ cấp dự án");
        DuAn(muc.MaDuAn,muc.TenDuAn);
        Dong("Từ ngày",muc.NgayBatDau.ToString("dd/MM/yyyy"));
        Dong("Đến ngày",muc.NgayKetThuc?.ToString("dd/MM/yyyy") ?? "Chưa xác định ngày kết thúc");
        Dong("Trạng thái chi trả",muc.TrangThaiChiTra);
        Dong("Lý do phụ cấp",muc.LyDo);
        Nhom("QUY ĐỊNH PHỤ CẤP HIỆN HÀNH");
        Dong("Mã quy định",muc.MaQuyDinhPhuCap);
        Dong("Tên quy định",quy_dinh?.Ten ?? muc.QuyDinhTen);
        if(quy_dinh is not null)
        {
            Dong("Mức theo quy định",Tien(quy_dinh.SoTienPhuCap));
            Dong("Ngày công tối thiểu",quy_dinh.NgayCongToiThieu.ToString("0.##",van_hoa)+" ngày");
            Dong("Điều kiện hưởng",quy_dinh.DieuKienHuong);
            Dong("Mô tả quy định",quy_dinh.MoTa);
        }
        else Dong("Thông tin quy định","Chưa có chi tiết quy định trong danh sách đã tải.");
    }

    public HopThoaiChiTietKhoanNhanVien(KhenThuongNhanVien muc,QuyDinhThuong? quy_dinh)
        : this("Chi tiết khen thưởng",muc.Ma,muc.TenNhanVien,muc.SoTienThuong)
    {
        Nhom("THÔNG TIN KHEN THƯỞNG");
        Dong("Mã khen thưởng",muc.Ma);
        NhanVien(muc.MaNhanVien,muc.TenNhanVien);
        Dong("Loại khoản",muc.MaDuAn is null ? "Thưởng theo quy định (không gắn dự án)" : "Thưởng dự án");
        DuAn(muc.MaDuAn,muc.TenDuAn);
        Dong("Ngày thưởng",muc.NgayThuong.ToString("dd/MM/yyyy"));
        Dong("Trạng thái chi trả",muc.TrangThaiChiTra);
        Dong("Lý do khen thưởng",muc.LyDo);
        Nhom("QUY ĐỊNH THƯỞNG HIỆN HÀNH");
        Dong("Mã quy định",muc.MaQuyDinhThuong);
        Dong("Tên quy định",quy_dinh?.Ten ?? muc.QuyDinhTen);
        if(quy_dinh is not null)
        {
            Dong("Mức theo quy định",Tien(quy_dinh.SoTienThuong));
            Dong("Ngày công tối thiểu",quy_dinh.NgayCongToiThieu.ToString("0.##",van_hoa)+" ngày");
            Dong("Ngày hiệu lực",quy_dinh.NgayHieuLuc.ToString("dd/MM/yyyy"));
            Dong("Điều kiện thưởng",quy_dinh.DieuKienThuong);
            Dong("Mô tả quy định",quy_dinh.MoTa);
        }
        else Dong("Thông tin quy định","Chưa có chi tiết quy định trong danh sách đã tải.");
    }

    private HopThoaiChiTietKhoanNhanVien(string tieu_de,string ma,string nhan_vien,decimal so_tien)
    {
        Text=$"{tieu_de} {ma}";Name="ChiTietKhoanNhanVien";
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(900,700);MinimumSize=new Size(680,500);
        ShowInTaskbar=false;MinimizeBox=false;BackColor=Color.White;Font=new Font("Segoe UI",10f);
        var bo_cuc=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(16)};
        foreach(float cao in new[] {38f,30f,42f})bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute,cao));
        bo_cuc.RowStyles.Add(new RowStyle(SizeType.Percent,100));bo_cuc.RowStyles.Add(new RowStyle(SizeType.Absolute,46));
        bo_cuc.Controls.Add(new Label {Text=tieu_de.ToUpper(van_hoa),Dock=DockStyle.Fill,ForeColor=Color.FromArgb(44,68,92),Font=new Font(Font.FontFamily,15f,FontStyle.Bold)},0,0);
        bo_cuc.Controls.Add(new Label {Text=$"{ma} · {nhan_vien}",Name="NhanVienKhoan",Dock=DockStyle.Fill,AutoEllipsis=true},0,1);
        bo_cuc.Controls.Add(new Label {Text="Số tiền đã ghi nhận: "+Tien(so_tien),Name="SoTienKhoan",Dock=DockStyle.Fill,
            TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8),BackColor=Color.FromArgb(226,243,237),ForeColor=Color.FromArgb(17,112,81),Font=new Font(Font,FontStyle.Bold)},0,2);
        bang.Columns.Add(new DataGridViewTextBoxColumn {Name="NoiDung",Width=220,SortMode=DataGridViewColumnSortMode.NotSortable});
        bang.Columns.Add(new DataGridViewTextBoxColumn {Name="ChiTiet",AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill,SortMode=DataGridViewColumnSortMode.NotSortable});
        bo_cuc.Controls.Add(bang,0,3);
        var dong_nut=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
        var dong=new Button {Text="Đóng",DialogResult=DialogResult.Cancel,MinimumSize=new Size(95,32),AutoSize=true};
        dong_nut.Controls.Add(dong);bo_cuc.Controls.Add(dong_nut,0,4);AcceptButton=CancelButton=dong;
        Controls.Add(bo_cuc);
    }

    private static string Tien(decimal so)=>so.ToString("N2",van_hoa)+" đ";
    private void Dong(string nhan,string? gia_tri)=>bang.Rows.Add(nhan,string.IsNullOrWhiteSpace(gia_tri)?"Chưa có thông tin":gia_tri);
    private void Nhom(string ten)
    {
        int vi_tri=bang.Rows.Add(ten,"");
        bang.Rows[vi_tri].DefaultCellStyle.BackColor=Color.FromArgb(232,239,245);
        bang.Rows[vi_tri].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
    }
    private void NhanVien(string ma,string ten)
    {
        Dong("Mã nhân viên",ma);
        Dong("Họ tên",ten.StartsWith(ma+" - ",StringComparison.OrdinalIgnoreCase)?ten[(ma.Length+3)..]:ten);
    }
    private void DuAn(string? ma,string ten)
    {
        Dong("Mã dự án",string.IsNullOrWhiteSpace(ma)?"Không gắn dự án":ma);
        if(!string.IsNullOrWhiteSpace(ma))Dong("Tên dự án",ten);
    }
}
