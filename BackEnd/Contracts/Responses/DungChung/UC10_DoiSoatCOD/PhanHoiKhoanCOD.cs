namespace LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;

/// <summary>Khoản thu và thông tin bàn giao/kiểm tra để Web và WinForms dùng chung.</summary>
public sealed class PhanHoiKhoanCOD
{
    public int MaPhieuThu { get; set; }
    public string MaDon { get; set; } = string.Empty;
    public string NguoiGiao { get; set; } = string.Empty;
    public DateTime ThoiDiemThu { get; set; }
    public decimal SoTienDaThu { get; set; }
    public decimal? SoTienBanGiao { get; set; }
    public decimal? ChenhLech { get; set; }
    public string? KetQuaDoiSoat { get; set; }
    public string? HuongXuLy { get; set; }
    public string? NguoiNhanBanGiao { get; set; }
    public DateTime? ThoiDiemBanGiao { get; set; }
    public string? NguoiKiemTra { get; set; }
    public DateTime? ThoiDiemCapNhat { get; set; }
    public List<PhanHoiLichSuDoiSoat> LichSu { get; set; } = new();
}
