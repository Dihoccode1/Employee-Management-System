using System;
using System.Collections.Generic;

namespace DAO;

/// <summary>Tổng hợp dùng chung giữa màn hình thống kê và báo cáo PDF.</summary>
// Gom ba bảng và các khoản tổng được ThongKeDuAnBUS.cs trả về cho màn hình và báo cáo PDF.
public sealed class TongHopThongKeDuAn
{
    [System.Text.Json.Serialization.JsonPropertyName("periodTitle")]
    public string KyTieuDe { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("budgetCriterionTitle")]
    public string NganSachTieuChiTieuDe { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("generatedAt")]
    public DateTime TaoLucLuc { get; set; } = DateTime.Now;
    [System.Text.Json.Serialization.JsonPropertyName("budgetRows")]

    public List<DongThongKeDuAn> NganSachCacDong { get; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("totalBudget")]
    public decimal TongNganSach { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("allowanceRows")]

    public List<DongThongKeDuAn> PhuCapCacDong { get; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("totalAllowance")]
    public decimal TongPhuCap { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("bonusRows")]

    public List<DongThongKeDuAn> ThuongCacDong { get; } = [];
    [System.Text.Json.Serialization.JsonPropertyName("totalBonus")]
    public decimal TongThuong { get; set; }
}
