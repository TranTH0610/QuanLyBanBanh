using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.DungChung.UC01_DangNhap;

/// <summary>Dữ liệu đăng nhập gửi từ Web hoặc Windows Forms.</summary>
public sealed class YeuCauDangNhap
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(50, ErrorMessage = "Tên đăng nhập tối đa 50 ký tự.")]
    public string TenDangNhap { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string MatKhau { get; init; } = string.Empty;
}
