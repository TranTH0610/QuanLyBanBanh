using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC08_TheoDoiVaHuyDon;

/// <summary>Lý do dùng cho phương thức HuyDon và ghi lịch sử, không nhận chủ đơn/trạng thái.</summary>
public sealed class YeuCauHuyDon
{
    [Required, StringLength(255)]
    public string LyDo { get; set; } = string.Empty;
}
