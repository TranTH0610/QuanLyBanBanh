using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;

namespace LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;

/// <summary>Snapshot đơn dùng lại phản hồi UC-06, kèm lịch sử xử lý.</summary>
public sealed class PhanHoiTheoDoiDon
{
    public PhanHoiDonDaDat DonHang { get; set; } = new();
    public List<PhanHoiLichSuDon> LichSu { get; set; } = new();
}

