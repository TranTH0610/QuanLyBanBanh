using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC14_QuanLyKhachHang;

/// <summary>Yêu cầu xác nhận khóa/mở kèm trạng thái đã đọc để tránh ghi đè.</summary>
public sealed class YeuCauKhoaMoKhachHang
{
    [Required]
    public bool? KhoaTaiKhoan { get; set; }

    [StringLength(255)]
    public string LyDo { get; set; } = string.Empty;

    [Required, RegularExpression("^(ACTIVE|LOCKED|INACTIVE)$")]
    public string TrangThaiTaiKhoanDaDoc { get; set; } = string.Empty;

    [Required, RegularExpression("^(NORMAL|BLOCKED)$")]
    public string TrangThaiHoSoDaDoc { get; set; } = string.Empty;
}
