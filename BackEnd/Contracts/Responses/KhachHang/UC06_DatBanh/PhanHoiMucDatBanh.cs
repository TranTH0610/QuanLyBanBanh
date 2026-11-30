namespace LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;

/// <summary>Một dòng xem trước hoặc snapshot đơn; không phải lớp Domain mới.</summary>
public sealed class PhanHoiMucDatBanh
{
    public int MaBanh { get; set; }
    public string TenBanh { get; set; } = string.Empty;
    public string? DuongDanHinhAnh { get; set; }
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public decimal ThanhTien { get; set; }
}
