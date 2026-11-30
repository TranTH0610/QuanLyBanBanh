using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.API.Configuration;

/// <summary>Cấu hình ký phiên; khóa bí mật chỉ nằm trong cấu hình cục bộ hoặc môi trường.</summary>
public sealed class CauHinhDangNhap
{
    public string NoiPhatHanh { get; init; } = string.Empty;
    public string NoiSuDung { get; init; } = string.Empty;
    public string KhoaKy { get; init; } = string.Empty;
    public int SoPhutHieuLuc { get; init; }

    /// <summary>Đọc và kiểm tra cấu hình trước khi API bắt đầu nhận yêu cầu.</summary>
    public static CauHinhDangNhap DocTu(IConfiguration cauHinh)
    {
        CauHinhDangNhap? dangNhap = cauHinh.GetSection("DangNhap").Get<CauHinhDangNhap>();
        if (dangNhap is null
            || string.IsNullOrWhiteSpace(dangNhap.NoiPhatHanh)
            || string.IsNullOrWhiteSpace(dangNhap.NoiSuDung)
            || string.IsNullOrWhiteSpace(dangNhap.KhoaKy)
            || Encoding.UTF8.GetByteCount(dangNhap.KhoaKy) < 32
            || dangNhap.SoPhutHieuLuc is < 1 or > 60)
        {
            throw new InvalidOperationException(
                "Cần cấu hình DangNhap với khóa ký riêng tối thiểu 32 byte và thời hạn 1–60 phút.");
        }

        return dangNhap;
    }

    /// <summary>Tạo khóa HMAC dùng đồng nhất khi phát hành và kiểm tra mã truy cập.</summary>
    public SymmetricSecurityKey TaoKhoaBaoMat()
    {
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(KhoaKy));
    }

    /// <summary>Kiểm tra chữ ký, nơi phát hành, nơi sử dụng và thời hạn của phiên.</summary>
    public TokenValidationParameters TaoThamSoXacThuc()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = NoiPhatHanh,
            ValidateAudience = true,
            ValidAudience = NoiSuDung,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = TaoKhoaBaoMat(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "unique_name",
            RoleClaimType = "role"
        };
    }
}
