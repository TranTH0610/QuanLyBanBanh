namespace LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;

/// <summary>Lịch sử hiển thị cho chủ đơn; không lộ định danh tài khoản nội bộ.</summary>
public sealed class PhanHoiLichSuDon
{
    public string? TrangThaiTu { get; set; }
    public string TrangThaiDen { get; set; } = string.Empty;
    public DateTime ThoiDiemChuyen { get; set; }
    public string? GhiChu { get; set; }
}
