using LoViSong.API.Authorization;
using LoViSong.BLL.KhachHang.UC02_DangKy;
using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký các thành phần UC-02; giao dịch được dùng chung trong một yêu cầu.</summary>
public static class DangKyDichVuDangKy
{
    /// <summary>Nối băm mật khẩu, lớp nghiệp vụ và kho dữ liệu của đăng ký khách hàng.</summary>
    public static IServiceCollection ThemDichVuDangKy(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<GiaoDichDuLieu>();
        dichVu.AddScoped<IGiaoDichDuLieu>(nguon => nguon.GetRequiredService<GiaoDichDuLieu>());
        dichVu.AddSingleton<IBamMatKhau, BoKiemTraMatKhau>();
        dichVu.AddScoped<IKhoKhachHang, KhoKhachHang>();
        dichVu.AddScoped<KhachHang>();
        dichVu.AddScoped<DichVuDangKy>();
        return dichVu;
    }
}
