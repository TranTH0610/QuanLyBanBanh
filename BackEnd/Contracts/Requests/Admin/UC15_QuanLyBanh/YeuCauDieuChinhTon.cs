using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;

/// <summary>Lượng tăng/giảm và lý do bắt buộc của UC-15.3.</summary>
public sealed class YeuCauDieuChinhTon
{
    public int SoLuongThayDoi { get; set; }
    [Required, StringLength(255)]
    public string LyDo { get; set; } = "";
}
