using LoViSong.API.Authorization;
using LoViSong.BLL.DungChung.UC01_DangNhap;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký các thành phần phục vụ UC-01 dùng chung cho Web và Desktop.</summary>
public static class DangKyDichVuDangNhap
{
    /// <summary>Nối Domain, DAL, BLL và cơ chế xác thực bằng mã truy cập có chữ ký.</summary>
    public static IServiceCollection ThemDichVuDangNhap(
        this IServiceCollection dichVu,
        IConfiguration cauHinh)
    {
        CauHinhDangNhap cauHinhDangNhap = CauHinhDangNhap.DocTu(cauHinh);

        dichVu.AddSingleton(cauHinhDangNhap);
        dichVu.AddSingleton<IKiemTraMatKhau, BoKiemTraMatKhau>();
        dichVu.AddSingleton<BoTaoPhienDangNhap>();
        dichVu.AddScoped<IKhoTaiKhoan, KhoTaiKhoan>();
        dichVu.AddScoped<TaiKhoan>();
        dichVu.AddScoped<DichVuDangNhap>();

        dichVu.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(tuyChon =>
            {
                tuyChon.MapInboundClaims = false;
                tuyChon.TokenValidationParameters = cauHinhDangNhap.TaoThamSoXacThuc();
            });
        dichVu.AddAuthorization();

        return dichVu;
    }
}
