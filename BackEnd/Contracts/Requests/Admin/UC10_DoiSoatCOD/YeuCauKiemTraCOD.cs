using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC10_DoiSoatCOD;

/// <summary>Chỉ cập nhật kết quả/hướng xử lý cùng phiên bản đã đọc, không nhận trường tiền.</summary>
public sealed class YeuCauKiemTraCOD
{
    [Required, StringLength(20)]
    public string KetQua { get; set; } = string.Empty;

    [StringLength(255)]
    public string HuongXuLy { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset? ThoiDiemDaDoc { get; set; }
}
