namespace LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;

/// <summary>Thông tin công khai phục vụ danh sách và chi tiết bánh, không lộ lượng đang giữ.</summary>
public sealed class PhanHoiBanh
{
    public int MaBanh { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string TenBanh { get; set; } = string.Empty;
    public decimal DonGiaHienHanh { get; set; }
    public string? MoTa { get; set; }
    public string? DuongDanHinhAnh { get; set; }
    public string TrangThaiBan { get; set; } = string.Empty;
    public int SoLuongKhaDung { get; set; }
    public bool CoTheDat { get; set; }
}
