using LoViSong.BLL.Admin.UC15_QuanLyBanh;
using LoViSong.BLL.DungChung.UC15_QuanLyBanh;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Nối UC-15 vào các kho và nhật ký dùng chung đã có.</summary>
public static class DangKyDichVuQuanLyBanh
{
    /// <summary>Chỉ đăng ký điều phối và đối tượng tồn cho UC quản lý bánh.</summary>
    public static IServiceCollection ThemDichVuQuanLyBanh(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<TonBanh>();
        dichVu.AddScoped<DichVuTraCuuTon>();
        dichVu.AddScoped<DichVuQuanLyBanh>();
        return dichVu;
    }
}
