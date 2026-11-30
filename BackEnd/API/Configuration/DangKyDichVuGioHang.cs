using LoViSong.BLL.KhachHang.UC07_GioHang;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Nối giỏ hàng vào các kho và lớp dùng chung đã có.</summary>
public static class DangKyDichVuGioHang
{
    /// <summary>Đăng ký UC-07 theo phạm vi một yêu cầu, dùng chung giao dịch dữ liệu.</summary>
    public static IServiceCollection ThemDichVuGioHang(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoGioHang, KhoGioHang>();
        dichVu.AddScoped<IKhoMucGioHang, KhoMucGioHang>();
        dichVu.AddScoped<GioHang>();
        dichVu.AddScoped<MucGioHang>();
        dichVu.AddScoped<DichVuGioHang>();
        return dichVu;
    }
}
