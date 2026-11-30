namespace LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;

/// <summary>Kết quả xác nhận đơn của chủ phiên, lấy đúng snapshot đã lưu.</summary>
public sealed class PhanHoiDonDaDat
{
    public int MaDonHang { get; set; }
    public string MaDon { get; set; } = string.Empty;
    public string TrangThaiDon { get; set; } = string.Empty;
    public string NguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNhan { get; set; } = string.Empty;
    public string DiaChiGiaoLucDat { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
    public decimal PhiGiaoHang { get; set; }
    public decimal TongCOD { get; set; }
    public DateTime ThoiDiemTao { get; set; }
    public List<PhanHoiMucDatBanh> CacMuc { get; set; } = new();
}
