namespace LoViSong.Contracts.Responses.KhachHang.UC02_DangKy;

/// <summary>Kết quả tạo tài khoản; không trả mật khẩu, giá trị băm hoặc phiên đăng nhập.</summary>
public sealed class PhanHoiDangKy
{
    public int MaTaiKhoan { get; init; }
    public int MaKhachHang { get; init; }
    public string TenDangNhap { get; init; } = string.Empty;
}
