namespace LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;

/// <summary>Hồ sơ liên hệ và trạng thái được phép tra cứu, không chứa mật khẩu/tên đăng nhập.</summary>
public sealed class PhanHoiKhachHang
{
    public int MaKhachHang { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string TrangThaiTaiKhoan { get; set; } = string.Empty;
    public string TrangThaiHoSo { get; set; } = string.Empty;
    public int SoDon { get; set; }
}
