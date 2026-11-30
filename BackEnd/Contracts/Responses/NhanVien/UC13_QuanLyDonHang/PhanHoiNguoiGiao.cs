namespace LoViSong.Contracts.Responses.NhanVien.UC13_QuanLyDonHang;

/// <summary>Thông tin tối thiểu để chọn người giao đang hoạt động.</summary>
public sealed class PhanHoiNguoiGiao
{
    public int MaNhanVien { get; set; }
    public string HoTen { get; set; } = string.Empty;
}
