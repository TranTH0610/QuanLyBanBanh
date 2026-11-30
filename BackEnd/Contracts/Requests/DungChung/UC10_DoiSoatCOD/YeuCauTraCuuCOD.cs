namespace LoViSong.Contracts.Requests.DungChung.UC10_DoiSoatCOD;

/// <summary>Lọc theo thời điểm thu UTC, mã đơn/tên người giao và tình trạng bàn giao.</summary>
public sealed class YeuCauTraCuuCOD
{
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public string? TuKhoa { get; set; }
    public string? TrangThai { get; set; }
}
