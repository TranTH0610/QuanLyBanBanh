namespace LoViSong.Contracts.Responses.NhanVien.UC13_QuanLyDonHang;

/// <summary>Lịch sử lần giao, giữ nguyên lý do/thời điểm của từng lần.</summary>
public sealed class PhanHoiLanGiaoNoiBo
{
    public int MaLanGiao { get; set; }
    public int MaNguoiGiaoHang { get; set; }
    public int LanThu { get; set; }
    public string KetQua { get; set; } = string.Empty;
    public string? LyDoThatBai { get; set; }
    public DateTime ThoiDiemBanGiao { get; set; }
    public DateTime? ThoiDiemKetQua { get; set; }
}
