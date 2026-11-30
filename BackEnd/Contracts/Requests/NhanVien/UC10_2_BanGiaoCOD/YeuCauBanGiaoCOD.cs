using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NhanVien.UC10_2_BanGiaoCOD;

/// <summary>Nhân viên xác nhận đã nhận tiền mặt và nhập số thực nhận.</summary>
public sealed class YeuCauBanGiaoCOD
{
    [Required, Range(typeof(decimal), "0", "999999999999.99")]
    public decimal? SoTienBanGiao { get; set; }

    public bool DaNhanTien { get; set; }
}
