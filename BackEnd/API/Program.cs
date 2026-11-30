using LoViSong.API.Configuration;

namespace LoViSong.API;

/// <summary>
/// Điểm khởi động BackEnd API của hệ thống LÒ VI SÓNG.
/// </summary>
public static class Program
{
    /// <summary>
    /// Nạp cấu hình, đăng ký dịch vụ và mở các đường dẫn của API.
    /// </summary>
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        // File cục bộ chứa mật khẩu được Git bỏ qua; biến môi trường có quyền ưu tiên.
        builder.Configuration
            .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables();

        builder.Services.AddControllers();
        builder.Services.AddDatabaseServices(builder.Configuration);
        builder.Services.ThemDichVuDangNhap(builder.Configuration);
        builder.Services.ThemDichVuDangKy();
        builder.Services.ThemDichVuThongTinCaNhan();
        builder.Services.ThemDichVuXemBanh();
        builder.Services.ThemDichVuTimKiemBanh();
        builder.Services.ThemDichVuGioHang();
        builder.Services.ThemDichVuDatBanh(builder.Configuration);
        builder.Services.ThemDichVuTheoDoiVaHuyDon();
        builder.Services.ThemDichVuKetQuaGiaoHang();
        builder.Services.ThemDichVuDoiSoatCOD();
        builder.Services.ThemDichVuQuanLyNhanVien();
        builder.Services.ThemDichVuBaoCao();
        builder.Services.ThemDichVuQuanLyDon();
        builder.Services.ThemDichVuQuanLyKhachHang();
        builder.Services.ThemDichVuQuanLyBanh();
        builder.Services.AddCors(tuyChon =>
        {
            tuyChon.AddPolicy("WebApi", chinhSach => chinhSach
                .WithOrigins(builder.Configuration.GetSection("Web:NguonChoPhep").Get<string[]>() ?? [])
                .WithMethods("GET", "POST", "PUT", "DELETE")
                .WithHeaders("Content-Type", "Authorization"));
        });

        WebApplication app = builder.Build();

        app.UseCors("WebApi");
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health/database");

        app.Run();
    }
}
