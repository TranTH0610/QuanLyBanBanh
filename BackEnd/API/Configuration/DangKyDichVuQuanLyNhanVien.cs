using LoViSong.BLL.Admin.UC11_QuanLyNhanVien;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký UC-11; dùng lại tài khoản, băm, giao dịch và nhật ký hiện có.</summary>
public static class DangKyDichVuQuanLyNhanVien
{
    /// <summary>Chỉ đăng ký lớp hồ sơ và dịch vụ mới của UC-11.</summary>
    public static IServiceCollection ThemDichVuQuanLyNhanVien(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoNhanVien, KhoNhanVien>();
        dichVu.AddScoped<NhanVien>();
        dichVu.AddScoped<DichVuQuanLyNhanVien>();
        return dichVu;
    }
}
