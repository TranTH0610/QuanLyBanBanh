using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;

/// <summary>Không cho sửa mã tài khoản, tên đăng nhập hoặc mật khẩu qua cập nhật hồ sơ.</summary>
public sealed class YeuCauCapNhatNhanVien
{
    [Required, StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[0-9+ ]{9,15}$")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required, RegularExpression("^(CUA_HANG|GIAO_HANG)$")]
    public string LoaiNhanVien { get; set; } = string.Empty;

    [Required, RegularExpression("^(ACTIVE|LOCKED|INACTIVE)$")]
    public string TrangThaiTaiKhoan { get; set; } = string.Empty;
}
