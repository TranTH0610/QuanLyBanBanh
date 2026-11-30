namespace LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;

/// <summary>Giá mới nhất và phí do BackEnd tính trước khi khách xác nhận.</summary>
public sealed class PhanHoiXemTruocDatBanh
{
    public string MaXacNhan { get; set; } = string.Empty;
    public decimal PhiGiaoHang { get; set; }
    public decimal TongTienBanh { get; set; }
    public decimal TongCOD { get; set; }
    public List<PhanHoiMucDatBanh> CacMuc { get; set; } = new();
}
