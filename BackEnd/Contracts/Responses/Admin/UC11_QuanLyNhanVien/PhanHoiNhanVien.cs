namespace LoViSong.Contracts.Responses.Admin.UC11_QuanLyNhanVien;

/// <summary>Thông tin hồ sơ và quyền truy cập, không chứa mật khẩu hay giá trị băm.</summary>
public sealed class PhanHoiNhanVien
{
    public int MaNhanVien { get; set; }
    public int MaTaiKhoan { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string LoaiNhanVien { get; set; } = string.Empty;
    public string TenDangNhap { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string TrangThaiNhanVien { get; set; } = string.Empty;
    public string TrangThaiTaiKhoan { get; set; } = string.Empty;
}
