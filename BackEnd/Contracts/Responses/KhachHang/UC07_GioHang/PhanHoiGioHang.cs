namespace LoViSong.Contracts.Responses.KhachHang.UC07_GioHang;

/// <summary>Giỏ của chủ phiên với tổng tiền do BackEnd tính.</summary>
public sealed class PhanHoiGioHang
{
    public List<PhanHoiMucGioHang> CacMuc { get; set; } = [];
    public decimal TongTienTamTinh { get; set; }
    public long TongSoLuong { get; set; }
}
