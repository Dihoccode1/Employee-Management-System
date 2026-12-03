namespace DAO;

public sealed record QuyDinhPhat
{
    public string Ma { get; init; } = "";
    public string Ten { get; init; } = "";
    public string MoTa { get; init; } = "";
    public decimal SoTienPhat { get; init; }
    public DateTime NgayHieuLuc { get; init; }
}
