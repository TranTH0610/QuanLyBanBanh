namespace LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;

/// <summary>Lượng bán theo mã bánh; doanh số lấy giá snapshot trong đơn, không gồm phí giao.</summary>
public sealed class PhanHoiBanhBanChay
{
    public int MaBanh { get; set; }
    public string TenBanh { get; set; } = string.Empty;
    public int SoLuongDaBan { get; set; }
    public decimal DoanhSoBanh { get; set; }
}
