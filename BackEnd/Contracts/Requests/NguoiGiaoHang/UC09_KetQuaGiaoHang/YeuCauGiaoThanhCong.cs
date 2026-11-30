using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NguoiGiaoHang.UC09_KetQuaGiaoHang;

/// <summary>Chỉ nhận số tiền thực thu và xác nhận thực tế; người giao/tổng COD lấy từ máy chủ.</summary>
public sealed class YeuCauGiaoThanhCong
{
    [Required]
    [Range(typeof(decimal), "0", "999999999999.99")]
    public decimal? SoTienThu { get; set; }

    public bool DaGiaoVaThuTien { get; set; }
}
