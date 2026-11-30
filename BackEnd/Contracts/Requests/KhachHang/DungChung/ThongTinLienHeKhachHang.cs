using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.DungChung;

/// <summary>Thông tin liên hệ và quy tắc kiểm tra dùng chung khi đăng ký hoặc cập nhật hồ sơ.</summary>
public class ThongTinLienHeKhachHang
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"\+?[0-9]{9,14}", ErrorMessage = "Điện thoại gồm 9–14 chữ số, có thể bắt đầu bằng +.")]
    public string SoDienThoai { get; init; } = string.Empty;

    private string? _email;

    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(254, ErrorMessage = "Email tối đa 254 ký tự.")]
    public string? Email
    {
        get => _email;
        init => _email = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
    }
}
