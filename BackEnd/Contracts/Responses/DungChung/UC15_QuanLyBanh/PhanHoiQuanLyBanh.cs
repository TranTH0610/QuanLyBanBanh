namespace LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;

/// <summary>Thông tin hiện hành và tồn thật phục vụ hai tác nhân nội bộ.</summary>
public sealed class PhanHoiQuanLyBanh
{
    public int MaBanh { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenBanh { get; set; } = "";
    public decimal DonGiaHienHanh { get; set; }
    public string? MoTa { get; set; }
    public string? DuongDanHinhAnh { get; set; }
    public string TrangThaiBan { get; set; } = "";
    public int? SoLuongHienCo { get; set; }
    public int? SoLuongDangGiu { get; set; }
    public int? SoLuongKhaDung { get; set; }
    public string CanhBao { get; set; } = "";
}

