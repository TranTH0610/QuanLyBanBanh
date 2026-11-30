namespace LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;

/// <summary>Ba báo cáo chỉ đọc, không trả thông tin nhận hàng hoặc tài khoản khách.</summary>
public sealed class PhanHoiBaoCao
{
    public int TongDonTaoTrongKy { get; set; }
    public int SoDonDaThuCOD { get; set; }
    public decimal DoanhThuThucThu { get; set; }
    public long TongSoBanhDaBan { get; set; }
    public Dictionary<string, int> DonTheoTrangThai { get; set; } = new();
    public List<PhanHoiBanhBanChay> BanhBanChay { get; set; } = new();
}
