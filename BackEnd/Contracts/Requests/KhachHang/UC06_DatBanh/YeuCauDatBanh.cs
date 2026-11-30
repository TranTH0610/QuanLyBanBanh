using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC06_DatBanh;

/// <summary>Thông tin giao và mã xác nhận từ BackEnd; không nhận chủ đơn, giá hoặc phí từ trình duyệt.</summary>
public sealed class YeuCauDatBanh
{
    [Required, StringLength(100)]
    public string NguoiNhan { get; set; } = string.Empty;
    [Required, RegularExpression(@"\+?[0-9]{9,14}")]
    public string SoDienThoaiNhan { get; set; } = string.Empty;
    [Required, StringLength(300)]
    public string DiaChiDayDu { get; set; } = string.Empty;
    [StringLength(255)]
    public string? GhiChu { get; set; }
    [Required, StringLength(1000)]
    public string MaXacNhan { get; set; } = string.Empty;
}
