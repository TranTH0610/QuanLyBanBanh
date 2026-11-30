using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC12_BaoCaoThongKe;

/// <summary>Khoảng thời gian UTC lấy từ ngày địa phương do Admin chọn.</summary>
public sealed class YeuCauBaoCao
{
    [Required]
    public DateTimeOffset? TuNgay { get; set; }

    [Required]
    public DateTimeOffset? DenNgay { get; set; }

    [Range(1, int.MaxValue)]
    public int SoKetQua { get; set; } = 10;
}
