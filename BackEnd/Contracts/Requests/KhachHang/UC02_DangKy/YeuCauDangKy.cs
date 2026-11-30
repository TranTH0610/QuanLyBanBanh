using System.ComponentModel.DataAnnotations;
using LoViSong.Contracts.Requests.KhachHang.DungChung;

namespace LoViSong.Contracts.Requests.KhachHang.UC02_DangKy;

/// <summary>Dữ liệu đăng ký công khai; không nhận vai trò hoặc trạng thái do người gọi tự gán.</summary>
public sealed class YeuCauDangKy : ThongTinLienHeKhachHang
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(50, ErrorMessage = "Tên đăng nhập tối đa 50 ký tự.")]
    public string TenDangNhap { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(8, ErrorMessage = "Mật khẩu cần ít nhất 8 ký tự.")]
    public string MatKhau { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [Compare(nameof(MatKhau), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string XacNhanMatKhau { get; init; } = string.Empty;

}
