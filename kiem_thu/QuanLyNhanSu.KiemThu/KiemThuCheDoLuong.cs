using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class KiemThuCheDoLuong
{
    public static Task TimTheoTenTrongBaBUSAsync()
    {
        void KiemTra(ArrayList danh_sach, Func<string, ArrayList> tim_kiem)
        {
            ArrayList ket_qua = tim_kiem("  hẢi  ");
            ChuongTrinh.XacNhan(ket_qua.Count == 2 && ReferenceEquals(ket_qua[0], danh_sach[0])
                && ReferenceEquals(ket_qua[1], danh_sach[2]), "Tìm tên trả đủ các bản ghi khớp, bỏ khoảng trắng và không phân biệt hoa thường.");
            ChuongTrinh.XacNhan(tim_kiem("Nguyễn").Count == 1, "Tìm được theo một phần họ tên tiếng Việt.");
            ChuongTrinh.XacNhan(tim_kiem("Không tồn tại").Count == 0, "Không khớp trả ArrayList rỗng.");
            ChuongTrinh.XacNhan(tim_kiem("   ").Count == 3, "Để trống tên trả toàn bộ danh sách đã đọc.");
            ket_qua.Clear();
            ChuongTrinh.XacNhan(danh_sach.Count == 3 && tim_kiem("Hải").Count == 2,
                "Sửa danh sách kết quả không làm mất bản ghi trong danh sách gốc.");
        }

        var bang_luong = BoTaoDichVu.TaoBangLuongDichVu("");
        bang_luong.DanhSach.AddRange(new[]
        {
            new BangLuong { Ma = "BL001", TenNhanVien = "Nguyễn Văn Hải" },
            new BangLuong { Ma = "BL002", TenNhanVien = "Trần Mai" },
            new BangLuong { Ma = "BL003", TenNhanVien = "Lê Quốc Hải" }
        });
        KiemTra(bang_luong.DanhSach, bang_luong.TimKiem);

        var phu_cap = BoTaoDichVu.TaoNhanVienThamNienPhuCapDichVu("");
        phu_cap.DanhSach.AddRange(new[]
        {
            new PhuCapNhanVien { Ma = "PCNV001", TenNhanVien = "Nguyễn Văn Hải" },
            new PhuCapNhanVien { Ma = "PCNV002", TenNhanVien = "Trần Mai" },
            new PhuCapNhanVien { Ma = "PCNV003", TenNhanVien = "Lê Quốc Hải" }
        });
        KiemTra(phu_cap.DanhSach, phu_cap.TimKiem);

        var khen_thuong = BoTaoDichVu.TaoNhanVienKhenThuongDichVu("");
        khen_thuong.DanhSach.AddRange(new[]
        {
            new KhenThuongNhanVien { Ma = "KT001", TenNhanVien = "Nguyễn Văn Hải" },
            new KhenThuongNhanVien { Ma = "KT002", TenNhanVien = "Trần Mai" },
            new KhenThuongNhanVien { Ma = "KT003", TenNhanVien = "Lê Quốc Hải" }
        });
        KiemTra(khen_thuong.DanhSach, khen_thuong.TimKiem);
        return Task.CompletedTask;
    }

    public static async Task TimKiemLuongAsync()
    {
        var nguon = new ArrayList { new BangLuong { Ma = "BL001", TenNhanVien = "An", LuongThucNhan = 100 }, new BangLuong { Ma = "BL002", TenNhanVien = "Bình", LuongThucNhan = 200.25m }, new BangLuong { Ma = "BL003", TenNhanVien = "An", LuongThucNhan = 300 }, "ignore" };
        List<BangLuong> TimKiem(BoLocTimKiemLuong loc) => TimKiemLuong.TimKiem<BangLuong>(nguon, loc, muc => $"{muc.Ma} {muc.TenNhanVien}", muc => muc.LuongThucNhan);
        var tat_ca = new BoLocTimKiemLuong("", CachGhepTimKiemLuong.TatCa, false, ToanTuTimKiemLuong.Bang, null);
        ChuongTrinh.XacNhan(TimKiem(tat_ca).Count == 3 && TimKiem(tat_ca with { TuKhoa = " bl002 " }).Single().Ma == "BL002", "Salary search includes codes, trimming and case-insensitive text.");
        ChuongTrinh.XacNhan(TimKiem(tat_ca with { TuKhoa = "An", GiaTri = 200, SoSanh = ToanTuTimKiemLuong.LonHon }).Single().Ma == "BL003", "Salary AND combines text and number.");
        var mot_trong_hai = tat_ca with { TuKhoa = "An", GiaTri = 200.25m, Ghep = CachGhepTimKiemLuong.BatKy };
        ChuongTrinh.XacNhan(TimKiem(mot_trong_hai).Count == 3 && TimKiem(mot_trong_hai with { PhuDinh = true }).Count == 0, "Salary OR/NOT apply to the combined matching set.");
        int[] mong_doi = [1, 2, 1, 2, 1, 2];
        var cac_toan_tu = Enum.GetValues<ToanTuTimKiemLuong>();
        for (int chi_so = 0; chi_so < cac_toan_tu.Length; chi_so++)
            ChuongTrinh.XacNhan(TimKiem(tat_ca with { GiaTri = 200.25m, SoSanh = cac_toan_tu[chi_so] }).Count == mong_doi[chi_so], "All six salary comparison operators work.");
        ChuongTrinh.XacNhan(TimKiem(tat_ca with { GiaTri = 200.25m, Ghep = CachGhepTimKiemLuong.BatKy }).Count == 1, "An empty keyword is ignored when only a numeric condition is supplied.");
        foreach (var loc in new[] { tat_ca with { PhuDinh = true }, tat_ca with { GiaTri = -1 }, tat_ca with { GiaTri = 1.001m }, tat_ca with { SoSanh = (ToanTuTimKiemLuong)99 }, tat_ca with { Ghep = (CachGhepTimKiemLuong)99 } })
            await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(TimKiemLuong.TimKiem<BangLuong>(new ArrayList(), loc, muc => muc.Ma, muc => muc.LuongThucNhan)));
        ChuongTrinh.XacNhan(nguon.Count == 4 && ((BangLuong)nguon[1]!).LuongThucNhan == 200.25m, "Salary search never changes source values.");
    }

    public static async Task ChamCongTimKiemAsync()
    {
        var dich_vu = new ChamCongBUS(new ChamCongDAO(new MyConnection("")));
        var nguon = new ArrayList
        {
            new ChamCong { Ma = "CC001", MaNhanVien = "NV001", TenNhanVien = "An", MaTrangThaiChamCong = "TTCC001", NgayLamViec = new DateTime(2026, 1, 1) },
            new ChamCong { Ma = "CC002", MaNhanVien = "NV002", TenNhanVien = "Bình", MaTrangThaiChamCong = "TTCC001", NgayLamViec = new DateTime(2026, 2, 1) },
            new ChamCong { Ma = "CC003", MaNhanVien = "NV003", TenNhanVien = "Châu", MaTrangThaiChamCong = "TTCC001", NgayLamViec = new DateTime(2026, 3, 1) },
            new ChamCong { Ma = "CC004", MaNhanVien = "NV002", TenNhanVien = "Bình", MaTrangThaiChamCong = "TTCC002", NgayLamViec = new DateTime(2026, 2, 1) }
        };
        string[] CacMa(BoLocChamCong loc) => dich_vu.TimKiemTheoBoLoc(nguon, "TTCC001", loc).Select(muc => muc.Ma).ToArray();
        ChuongTrinh.XacNhan(CacMa(new()).Length == 3, "Attendance filters remain inside the selected status.");
        ChuongTrinh.XacNhan(CacMa(new() { NhanVien = " bình ", LamViecTu = new DateTime(2026, 2, 1, 20, 0, 0), LamViecDen = new DateTime(2026, 2, 1) }).SequenceEqual(new[] { "CC002" }), "Attendance AND handles text and inclusive calendar dates.");
        var mot_trong_hai = new BoLocChamCong { Ma = "CC001", LamViecTu = new DateTime(2026, 1, 15), LamViecDen = new DateTime(2026, 2, 15), KhopBatKy = true };
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai).SequenceEqual(new[] { "CC001", "CC002" }), "Attendance OR keeps the date range together and never includes another status.");
        ChuongTrinh.XacNhan(CacMa(mot_trong_hai with { LoaiTruKetQuaKhop = true }).SequenceEqual(new[] { "CC003" }), "Attendance NOT stays inside the parent status.");
        ChuongTrinh.XacNhan(dich_vu.TimKiem(nguon, "TTCC001", "cc002").Single().Ma == "CC002", "Quick attendance search includes the record code.");
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), "", new() { LoaiTruKetQuaKhop = true })));
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), "", new() { LamViecTu = new DateTime(2026, 3, 1), LamViecDen = new DateTime(2026, 2, 1) })));
        ChuongTrinh.XacNhan(nguon.Count == 4, "Attendance search does not modify the source.");
    }

    public static async Task TrangThaiTimKiemAsync()
    {
        var dich_vu = new TrangThaiChamCongBUS(new TrangThaiChamCongDAO(new MyConnection("")));
        var nguon = new ArrayList
        {
            new TrangThaiChamCong { Ma = "TTCC001", ChamCongTrangThai = "Có mặt", MoTa = "Đi làm" },
            new TrangThaiChamCong { Ma = "TTCC002", ChamCongTrangThai = "Nghỉ phép", MoTa = "Được duyệt" },
            new TrangThaiChamCong { Ma = "TTCC003", ChamCongTrangThai = "Nghỉ không phép", MoTa = "Chưa duyệt" }
        };
        ChuongTrinh.XacNhan(dich_vu.TimKiemTheoBoLoc(nguon, new() { Ten = " NGHỈ ", MoTa = "Được" }).Single().Ma == "TTCC002", "Status search combines name/description with AND.");
        var mot_trong_hai = new BoLocTrangThaiChamCong { Ma = "TTCC001", Ten = "Nghỉ phép", KhopBatKy = true };
        ChuongTrinh.XacNhan(dich_vu.TimKiemTheoBoLoc(nguon, mot_trong_hai).Count == 2 && dich_vu.TimKiemTheoBoLoc(nguon, mot_trong_hai with { LoaiTruKetQuaKhop = true }).Single().Ma == "TTCC003", "Status OR/NOT combine independent fields.");
        ChuongTrinh.XacNhan(dich_vu.TimKiem(nguon, "ttcc002").Single().Ma == "TTCC002", "Quick status search includes the code.");
        await ChuongTrinh.KiemTraBaoLoi<ArgumentException>(() => Task.FromResult(dich_vu.TimKiemTheoBoLoc(new ArrayList(), new() { LoaiTruKetQuaKhop = true })));
    }
}
