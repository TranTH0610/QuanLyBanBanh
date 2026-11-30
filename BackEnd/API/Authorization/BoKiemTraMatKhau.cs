using LoViSong.Domain;
using LoViSong.BLL.KhachHang.UC02_DangKy;
using Microsoft.AspNetCore.Identity;

namespace LoViSong.API.Authorization;

/// <summary>Kiểm tra giá trị băm theo định dạng ASP.NET Core Identity.</summary>
public sealed class BoKiemTraMatKhau : IKiemTraMatKhau, IBamMatKhau
{
    private readonly PasswordHasher<object> _boBam = new();
    private readonly object _nguCanh = new();

    /// <summary>Tạo giá trị băm IdentityV3 có salt ngẫu nhiên, dùng cho tài khoản đăng ký mới.</summary>
    public string Bam(string matKhau)
    {
        return _boBam.HashPassword(_nguCanh, matKhau);
    }

    /// <summary>Chấp nhận mật khẩu khớp; giá trị băm hỏng được coi là xác thực thất bại.</summary>
    public bool KiemTra(string matKhauBam, string matKhauNhap)
    {
        try
        {
            PasswordVerificationResult ketQua = _boBam.VerifyHashedPassword(
                _nguCanh, matKhauBam, matKhauNhap);

            return ketQua != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
