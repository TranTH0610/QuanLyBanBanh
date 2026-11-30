using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;

/// <summary>Ba phương án đã được duyệt: giao lại, trả bánh hoặc ghi hướng xử lý.</summary>
public sealed class YeuCauXuLyGiaoThatBai
{
    [Required, RegularExpression("^(GIAO_LAI|TRA_BANH|CHO_XU_LY)$")]
    public string PhuongAn { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string GhiChu { get; set; } = string.Empty;

    public int? MaNguoiGiaoHang { get; set; }
    public bool DaBanGiaoThucTe { get; set; }
    public bool DaNhanVaKiemTraBanh { get; set; }
    public List<SoLuongBanhHu> CacLoaiBanh { get; set; } = new();
}
