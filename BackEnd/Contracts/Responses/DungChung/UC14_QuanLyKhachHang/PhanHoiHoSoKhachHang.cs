using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;

namespace LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;

/// <summary>Thông tin liên hệ kèm danh sách lịch sử đơn dùng lại DTO UC-08.</summary>
public sealed class PhanHoiHoSoKhachHang
{
    public PhanHoiKhachHang KhachHang { get; set; } = new();
    public List<PhanHoiTomTatDon> CacDon { get; set; } = new();
}
