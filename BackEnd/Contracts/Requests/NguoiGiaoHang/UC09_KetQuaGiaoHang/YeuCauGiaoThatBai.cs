using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NguoiGiaoHang.UC09_KetQuaGiaoHang;

/// <summary>Lý do được nhập bởi người giao đã xác thực.</summary>
public sealed class YeuCauGiaoThatBai
{
    [Required, StringLength(255)]
    public string LyDo { get; set; } = string.Empty;
}
