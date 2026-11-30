namespace LoViSong.Contracts.Responses.KhachHang.UC07_GioHang;

/// <summary>Thông tin mục giỏ và khả dụng hiện tại, không phải ảnh chụp đơn đã đặt.</summary>
public sealed class PhanHoiMucGioHang
{
    public int MaBanh { get; set; }
    public string TenBanh { get; set; } = string.Empty;
    public string? DuongDanHinhAnh { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGiaTamTinh { get; set; }
    public decimal ThanhTien { get; set; }
    public int SoLuongKhaDung { get; set; }
    public bool ConKhaDung { get; set; }
    public string? CanhBao { get; set; }
}
