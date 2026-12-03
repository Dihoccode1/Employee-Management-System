namespace DAO;

public sealed class TraCuuDuAnDAO
{
    private readonly MyConnection _bo_tao_ket_noi;

    public TraCuuDuAnDAO(MyConnection bo_tao_ket_noi)
    {
        _bo_tao_ket_noi = bo_tao_ket_noi;
    }

    public Task<List<MucTraCuu>> LayPhongBanAsync()
    {
        return DocAsync("SELECT Department_ID, Department_ID + N' - ' + Name AS Name FROM dbo.Departments ORDER BY Name;");
    }

    public Task<List<MucTraCuu>> LayNhanVienAsync()
    {
        // Giữ cả nhân viên đã nghỉ để vẫn xem/sửa được dữ liệu lịch sử.
        return DocAsync("SELECT Employee_ID, Employee_ID + N' - ' + FullName AS Name FROM dbo.Employees ORDER BY FullName;");
    }

    private async Task<List<MucTraCuu>> DocAsync(string truy_van)
    {
        var cac_muc = new List<MucTraCuu>();
        using var ket_noi = _bo_tao_ket_noi.TaoKetNoi();
        await ket_noi.OpenAsync();
        using var lenh = ket_noi.CreateCommand();
        // query chỉ nhận các câu SQL cố định ở hai hàm phía trên.
        lenh.CommandText = truy_van;
        using var bo_doc = await lenh.ExecuteReaderAsync();
        while (await bo_doc.ReadAsync())
            cac_muc.Add(new MucTraCuu { Ma = bo_doc.GetString(0), Ten = bo_doc.GetString(1) });
        return cac_muc;
    }
}
