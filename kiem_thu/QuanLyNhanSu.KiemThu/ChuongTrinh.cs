using System.Collections;
using BUS;
using DAO;

namespace QuanLyNhanSu.KiemThu;

internal static class ChuongTrinh
{
    private static int _da_dat;

    private static async Task Main(string[] tham_so)
    {
        // Chế độ này chỉ đọc co_so_du_lieu đang cấu hình và xuất tệp kiểm tra vào bin/DemoAuditFiles.
        if (tham_so.Contains("--live-read"))
        {
            string chuoi_ket_noi = Environment.GetEnvironmentVariable("HRM_CONNECTION_STRING")
                ?? throw new InvalidOperationException("Cần HRM_CONNECTION_STRING cho kiểm tra chỉ đọc.");
            await KiemThuSanSangBaoCao.DocTrucTiepAsync(chuoi_ket_noi);
            return;
        }
        await KiemTra("Project: validation, insert and update", KiemThuDanhSachDuAnAsync);
        await KiemTra("Detail: manual money and progress", KiemThuCacChiTietAsync);
        await KiemTra("Task: date, hours and percentage validation", KiemThuCacCongViecAsync);
        await KiemTra("Assignment: employee and manual state", KiemThuDanhSachPhanCongAsync);
        await KiemTra("Search: ArrayList, empty term, case and no mutation", KiemThuTimKiemAsync);
        await KiemTra("Employee filters: AND, OR, NOT, ranges and empty input", KiemThuTimKiemNhanVien.ThucHienAsync);
        await KiemTra("Department filters: code, name, description, AND/OR/NOT", KiemThuPhongBan.ThucHienAsync);
        await KiemTra("Position filters: text, allowance range and AND/OR/NOT", KiemThuChucVu.ThucHienAsync);
        await KiemTra("Project filters: lookup IDs, budget, dates and AND/OR/NOT", KiemThuBoLocDuAn.ThucHienAsync);
        await KiemTra("Task filters: text, detail, progress, dates and AND/OR/NOT", KiemThuTimKiemCongViec.CacCongViecAsync);
        await KiemTra("Assignment filters: employee/task, progress, score, dates and AND/OR/NOT", KiemThuTimKiemCongViec.DanhSachPhanCongAsync);
        await KiemTra("Detail filters: project scope, progress, allowance and bonus", KiemThuTimKiemCongViec.CacChiTietAsync);
        await KiemTra("Salary filters: numeric operators, AND/OR/NOT and validation", KiemThuCheDoLuong.TimKiemLuongAsync);
        await KiemTra("Lọc bảng lương: kỳ, trạng thái, phạt, các khoản tiền, AND/OR/NOT", KiemThuLocBangLuong.ThucHienAsync);
        await KiemTra("Bộ lọc riêng 6 bảng lương/công/quy định: danh sách, khoảng số/ngày, AND/OR/NOT", KiemThuLocThongTinLuong.ThucHienAsync);
        await KiemTra("Tìm theo tên và trả ArrayList trong 3 BUS lương", KiemThuCheDoLuong.TimTheoTenTrongBaBUSAsync);
        await KiemTra("Giải thích nguồn của từng khoản lương", KiemThuGiaiThichLuong.ThucHienAsync);
        await KiemTra("Xuất chi tiết lương Excel: nhiều dự án, Unicode, số tiền lẻ", KiemThuXuatChiTietLuong.ThucHienAsync);
        await KiemTra("Attendance filters: status scope, employees and dates", KiemThuCheDoLuong.ChamCongTimKiemAsync);
        await KiemTra("Attendance status filters: code, name and description", KiemThuCheDoLuong.TrangThaiTimKiemAsync);
        await KiemTra("Nhập công tháng: lịch, tổng ngày, phân loại nghỉ và công tính lương", KiemThuNhapCongThang.ThucHienAsync);
        await KiemTra("Giới hạn tháng khi Thêm: tháng cũ/hiện tại, chặn tương lai, cho kế hoạch dự kiến", KiemThuKyThemMoi.ThucHienAsync);
        await KiemTra("Statistics: periods, date boundaries, totals and Excel", KiemThuThongKe.ThucHienAsync);
        await KiemTra("HR statistics: payroll, departments, hires and attendance", KiemThuThongKeNhanSu.ThucHienAsync);
        if (tham_so.Contains("--sql") || tham_so.Contains("--demo-audit"))
            await KiemTra("SQL: scripts, CRUD, foreign keys and manual values",
                () => KiemThuTichHopSQL.ThucHienAsync(tham_so.Contains("--demo-audit")));
        Console.WriteLine($"Passed {_da_dat} test groups.");
    }

    private static async Task KiemTra(string ten, Func<Task> thao_tac)
    {
        await thao_tac();
        _da_dat++;
        Console.WriteLine($"PASS: {ten}");
    }

    internal static void XacNhan(bool dieu_kien, string thong_bao)
    {
        if (!dieu_kien) throw new Exception(thong_bao);
    }

    internal static async Task KiemTraBaoLoi<TException>(Func<Task> thao_tac) where TException : Exception
    {
        try { await thao_tac(); }
        catch (TException) { return; }
        throw new Exception($"Expected {typeof(TException).Name}.");
    }

    private static async Task KiemThuDanhSachDuAnAsync()
    {
        var dao = new DuAnDAOGiaLap();
        var dich_vu = new DuAnBUS(dao);
        DuAn HopLe() => new()
        {
            Ten = "  Dự án A  ",
            TrangThai = " Đang làm ",
            MaPhongBan = "1",
            QuanLyMa = "2",
            NgayBatDau = new DateTime(2026, 11, 1),
            HanHoanThanh = new DateTime(2026, 11, 30)
        };
        var muc = HopLe();
        XacNhan(await dich_vu.LuuAsync(muc) == "7", "Insert must return new identity.");
        XacNhan(muc.Ten == "Dự án A" && muc.TrangThai == "Đang làm", "Trim text.");
        muc.Ma = "5";
        XacNhan(await dich_vu.LuuAsync(muc) == "5", "Update must preserve identity.");
        foreach (Action<DuAn> thay_doi in new Action<DuAn>[]
        {
            x => x.Ten = " ", x => x.Ten = new string('a', 201), x => x.TrangThai = "",
            x => x.MaPhongBan = "", x => x.QuanLyMa = "", x => x.NganSach = -1,
            x => x.NganSach = 0.001m, x => x.NganSach = 10000000000000000m,
            x => x.HanHoanThanh = x.NgayBatDau.AddDays(-1), x => x.NgayKetThuc = x.NgayBatDau.AddDays(-1),
            x => x.Ma = null!, x => x.MoTa = new string('a', 2001)
        })
        {
            muc = HopLe(); thay_doi(muc);
            await KiemTraBaoLoi<ArgumentException>(() => dich_vu.LuuAsync(muc));
        }
        XacNhan(dao.GhiSoLuong == 2, "Invalid input must not reach DAO.");
        muc = HopLe(); muc.NgayKetThuc = muc.HanHoanThanh.AddDays(5);
        await dich_vu.LuuAsync(muc);
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.XoaAsync(""));
        await dich_vu.XoaAsync("5");
        XacNhan(dao.GhiSoLuong == 4, "Allow late completion and valid delete.");
    }

    private static async Task KiemThuCacChiTietAsync()
    {
        var dao = new ChiTietDuAnDAOGiaLap();
        var dich_vu = new ChiTietDuAnBUS(dao);
        var muc = new ChiTietDuAn
        {
            MaDuAn = "1",
            TrangThai = "Tùy nhập",
            PhanTramHoanThanh = 13.25m,
            PhuCap = 123456.78m,
            Thuong = 654321.09m
        };
        await dich_vu.LuuAsync(muc);
        XacNhan(muc.PhuCap == 123456.78m && muc.Thuong == 654321.09m &&
               muc.PhanTramHoanThanh == 13.25m && muc.TrangThai == "Tùy nhập", "Manual values must stay unchanged.");
        foreach (Action<ChiTietDuAn> thay_doi in new Action<ChiTietDuAn>[]
        {
            x => x.PhanTramHoanThanh = 100.01m, x => x.PhanTramHoanThanh = -1,
            x => x.Thuong = -1, x => x.PhuCap = -1, x => x.Thuong = 1.001m,
            x => x.MaDuAn = "", x => x.TrangThai = " "
        })
        {
            var khong_hop_le = new ChiTietDuAn { MaDuAn = "1", TrangThai = "A" };
            thay_doi(khong_hop_le);
            await KiemTraBaoLoi<ArgumentException>(() => dich_vu.LuuAsync(khong_hop_le));
        }
        XacNhan(dao.GhiSoLuong == 1, "Invalid detail must not reach DAO.");
    }

    private static async Task KiemThuCacCongViecAsync()
    {
        var dao = new CongViecDuAnDAOGiaLap();
        var dich_vu = new CongViecDuAnBUS(dao);
        CongViecDuAn HopLe() => new()
        {
            Ten = "Công việc",
            MaChiTietDuAn = "1",
            TrangThai = "Tạm dừng",
            NgayBatDau = new DateTime(2026, 11, 1),
            HanHoanThanh = new DateTime(2026, 11, 2),
            NgayHoanThanh = new DateTime(2026, 11, 4),
            PhanTramHoanThanh = 100,
            GioDuKien = 1.25m
        };
        var muc = HopLe();
        await dich_vu.LuuAsync(muc);
        foreach (Action<CongViecDuAn> thay_doi in new Action<CongViecDuAn>[]
        {
            x => x.MaChiTietDuAn = "", x => x.Ten = "", x => x.GioDuKien = -1,
            x => x.GioDuKien = 100000000m, x => x.PhanTramHoanThanh = 101,
            x => x.PhanTramHoanThanh = -0.01m, x => x.NgayHoanThanh = x.NgayBatDau.AddDays(-1),
            x => x.HanHoanThanh = x.NgayBatDau.AddDays(-1), x => x.DoUuTien = new string('a', 51)
        })
        {
            muc = HopLe(); thay_doi(muc);
            await KiemTraBaoLoi<ArgumentException>(() => dich_vu.LuuAsync(muc));
        }
        XacNhan(dao.GhiSoLuong == 1, "Invalid task must not reach DAO.");
    }

    private static async Task KiemThuDanhSachPhanCongAsync()
    {
        var dao = new PhanCongDAOGiaLap();
        var dich_vu = new PhanCongBUS(dao);
        var muc = new PhanCong
        {
            CongViecMa = "1",
            MaNhanVien = "2",
            TrangThai = "Chờ duyệt",
            PhanTramHoanThanh = 45.5m,
            NgayPhanCong = new DateTime(2026, 11, 1),
            NgayBatDau = new DateTime(2026, 11, 2),
            HanHoanThanh = new DateTime(2026, 11, 3)
        };
        await dich_vu.LuuAsync(muc);
        XacNhan(muc.NgayHoanThanh == null && muc.TrangThai == "Chờ duyệt" &&
               muc.PhanTramHoanThanh == 45.5m, "No automatic date/status/progress changes.");
        muc.MaNhanVien = "";
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.LuuAsync(muc));
        muc.MaNhanVien = "2"; muc.CongViecMa = "";
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.LuuAsync(muc));
        muc.CongViecMa = "1"; muc.PhanTramHoanThanh = 101;
        await KiemTraBaoLoi<ArgumentException>(() => dich_vu.LuuAsync(muc));
        XacNhan(dao.GhiSoLuong == 1, "Invalid assignment must not reach DAO.");
    }

    private static Task KiemThuTimKiemAsync()
    {
        var danh_sach_du_an = new ArrayList
        {
            new DuAn { Ma = "1", Ten = "Alpha", TenPhongBan = "Kỹ thuật", TenQuanLy = "An", TrangThai = "Doing" },
            new DuAn { Ma = "2", Ten = "Beta", TrangThai = "Done" }
        };
        var du_an_dich_vu = new DuAnBUS(new DuAnDAOGiaLap());
        XacNhan(du_an_dich_vu.TimKiem(danh_sach_du_an, "  ALPHA ").Count == 1, "Case insensitive and trimmed.");
        XacNhan(du_an_dich_vu.TimKiem(danh_sach_du_an, "").Count == 2, "Empty search must return all.");
        XacNhan(du_an_dich_vu.TimKiem(danh_sach_du_an, "Kỹ thuật").Count == 1, "Find department.");
        XacNhan(du_an_dich_vu.TimKiem(danh_sach_du_an, "missing").Count == 0 && danh_sach_du_an.Count == 2, "Do not mutate source.");
        XacNhan(new ChiTietDuAnBUS(new ChiTietDuAnDAOGiaLap()).TimKiem(new ArrayList
        {
            new ChiTietDuAn { Ma = "9", TenDuAn = "Alpha" }
        }, "9").Count == 1, "Find detail ID.");
        XacNhan(new CongViecDuAnBUS(new CongViecDuAnDAOGiaLap()).TimKiem(new ArrayList
        {
            new CongViecDuAn { DoUuTien = "Cao" }
        }, "cao").Count == 1, "Find task priority.");
        XacNhan(new PhanCongBUS(new PhanCongDAOGiaLap()).TimKiem(new ArrayList
        {
            new PhanCong { TenNhanVien = "Nguyễn Văn An" }
        }, "VĂN AN").Count == 1, "Find employee.");
        return Task.CompletedTask;
    }
}
