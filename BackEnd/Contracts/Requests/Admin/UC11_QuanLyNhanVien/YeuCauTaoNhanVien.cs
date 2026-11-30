using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;

/// <summary>Dữ liệu cấp tài khoản nhân viên; chỉ cho hai loại công việc được đặc tả.</summary>
public sealed class YeuCauTaoNhanVien
{
    [Required, StringLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required, RegularExpression(@"^[0-9+ ]{9,15}$")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required, RegularExpression("^(CUA_HANG|GIAO_HANG)$")]
    public string LoaiNhanVien { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string TenDangNhap { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string MatKhau { get; set; } = string.Empty;
}
