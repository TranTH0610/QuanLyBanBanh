using LoViSong.BLL.KhachHang.UC03_ThongTinCaNhan;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Nối các thành phần UC-03 với các lớp KhachHang và giao dịch đã dùng chung.</summary>
public static class DangKyDichVuThongTinCaNhan
{
    /// <summary>Đăng ký kho địa chỉ, lớp địa chỉ và dịch vụ thông tin cá nhân.</summary>
    public static IServiceCollection ThemDichVuThongTinCaNhan(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoDiaChiGiao, KhoDiaChiGiao>();
        dichVu.AddScoped<DiaChiGiao>();
        dichVu.AddScoped<DichVuThongTinCaNhan>();
        return dichVu;
    }
}
