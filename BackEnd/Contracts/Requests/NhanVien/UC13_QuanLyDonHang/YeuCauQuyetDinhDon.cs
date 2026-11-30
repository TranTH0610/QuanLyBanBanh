using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;

/// <summary>Nhân viên xác nhận hoặc từ chối; lý do được kiểm tra theo quyết định.</summary>
public sealed class YeuCauQuyetDinhDon
{
    [Required]
    public bool? DongY { get; set; }

    [StringLength(255)]
    public string LyDo { get; set; } = string.Empty;
}
