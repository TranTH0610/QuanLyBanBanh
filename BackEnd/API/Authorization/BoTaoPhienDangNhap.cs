using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LoViSong.API.Configuration;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Domain;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.API.Authorization;

/// <summary>Phát hành mã truy cập có chữ ký từ tài khoản đã được BLL xác thực.</summary>
public sealed class BoTaoPhienDangNhap
{
    private readonly CauHinhDangNhap _cauHinh;

    /// <summary>Nhận cấu hình phiên đã được kiểm tra lúc khởi động.</summary>
    public BoTaoPhienDangNhap(CauHinhDangNhap cauHinh)
    {
        _cauHinh = cauHinh;
    }

    /// <summary>Tạo phiên ngắn hạn; vai trò luôn lấy từ tài khoản trong database.</summary>
    public PhanHoiDangNhap TaoPhien(TaiKhoan taiKhoan)
    {
        DateTimeOffset thoiDiemTao = DateTimeOffset.UtcNow;
        DateTimeOffset hetHanLuc = thoiDiemTao.AddMinutes(_cauHinh.SoPhutHieuLuc);
        string vaiTro = taiKhoan.LayVaiTro();

        Claim[] thongTinPhien =
        [
            new(JwtRegisteredClaimNames.Sub, taiKhoan.MaTaiKhoan.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.UniqueName, taiKhoan.TenDangNhap),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("role", vaiTro)
        ];

        JwtSecurityToken phien = new(
            issuer: _cauHinh.NoiPhatHanh,
            audience: _cauHinh.NoiSuDung,
            claims: thongTinPhien,
            notBefore: thoiDiemTao.UtcDateTime,
            expires: hetHanLuc.UtcDateTime,
            signingCredentials: new SigningCredentials(
                _cauHinh.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));

        return new PhanHoiDangNhap
        {
            MaTaiKhoan = taiKhoan.MaTaiKhoan,
            TenDangNhap = taiKhoan.TenDangNhap,
            VaiTro = vaiTro,
            MaTruyCap = new JwtSecurityTokenHandler().WriteToken(phien),
            HetHanLuc = hetHanLuc
        };
    }
}
