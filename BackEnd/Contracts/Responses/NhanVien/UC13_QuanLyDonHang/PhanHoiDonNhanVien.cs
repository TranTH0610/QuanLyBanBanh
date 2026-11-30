using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;

namespace LoViSong.Contracts.Responses.NhanVien.UC13_QuanLyDonHang;

/// <summary>Dùng lại snapshot đơn/chi tiết và lịch sử, kèm thông tin phục vụ xử lý nội bộ.</summary>
public sealed class PhanHoiDonNhanVien
{
    public PhanHoiDonDaDat DonHang { get; set; } = new();
    public List<PhanHoiLichSuDon> LichSu { get; set; } = new();
    public List<PhanHoiLanGiaoNoiBo> CacLanGiao { get; set; } = new();
    public Dictionary<int, int> TongLuongDangGiu { get; set; } = new();
}
