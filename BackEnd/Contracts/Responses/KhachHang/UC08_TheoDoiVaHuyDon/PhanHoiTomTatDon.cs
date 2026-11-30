namespace LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;

/// <summary>Bốn thông tin danh sách đơn theo đặc tả UC-08.1.</summary>
public sealed class PhanHoiTomTatDon
{
    public string MaDon { get; set; } = string.Empty;
    public DateTime ThoiDiemTao { get; set; }
    public decimal TongCOD { get; set; }
    public string TrangThaiDon { get; set; } = string.Empty;
}

