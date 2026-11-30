using LoViSong.BLL.Admin.UC14_QuanLyKhachHang;
using LoViSong.BLL.DungChung.UC14_QuanLyKhachHang;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký UC-14 trên các entity và kho dùng chung đã có.</summary>
public static class DangKyDichVuQuanLyKhachHang
{
    /// <summary>Nối dịch vụ tra cứu và khóa/mở với API.</summary>
    public static IServiceCollection ThemDichVuQuanLyKhachHang(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<DichVuTraCuuKhachHang>();
        dichVu.AddScoped<DichVuKhoaMoKhachHang>();
        return dichVu;
    }
}
