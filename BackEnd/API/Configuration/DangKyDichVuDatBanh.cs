using LoViSong.API.Authorization;
using LoViSong.BLL.KhachHang.UC06_DatBanh;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Nối UC-06 với Domain/DAL dùng chung và phí do người dùng chốt.</summary>
public static class DangKyDichVuDatBanh
{
    /// <summary>Đăng ký theo request để tất cả ghi dùng chung một transaction.</summary>
    public static IServiceCollection ThemDichVuDatBanh(this IServiceCollection dichVu, IConfiguration cauHinh)
    {
        decimal phiGiao = cauHinh.GetValue<decimal?>("DatBanh:PhiGiaoHang")
            ?? throw new InvalidOperationException("Chưa cấu hình phí giao hàng cho đặt bánh.");
        if (phiGiao < 0 || phiGiao > 999999999999.99m)
        {
            throw new InvalidOperationException("Phí giao hàng trong cấu hình không hợp lệ.");
        }

        dichVu.AddScoped<IKhoDonHang, KhoDonHang>();
        dichVu.AddScoped<IKhoChiTietDon, KhoChiTietDon>();
        dichVu.AddScoped<DonHang>();
        dichVu.AddScoped<ChiTietDon>();
        dichVu.AddSingleton<IBaoVeXacNhanDatBanh, BaoVeXacNhanDatBanh>();
        dichVu.AddScoped<DichVuKiemTraVaGiuBanh>();
        dichVu.AddScoped(nguon => new DichVuDatBanh(
            nguon.GetRequiredService<LoViSong.Domain.KhachHang>(),
            nguon.GetRequiredService<GioHang>(), nguon.GetRequiredService<MucGioHang>(),
            nguon.GetRequiredService<DonHang>(), nguon.GetRequiredService<ChiTietDon>(),
            nguon.GetRequiredService<IKhoGioHang>(), nguon.GetRequiredService<IKhoDonHang>(),
            nguon.GetRequiredService<IKhoChiTietDon>(), nguon.GetRequiredService<IGiaoDichDuLieu>(),
            nguon.GetRequiredService<DichVuKiemTraVaGiuBanh>(),
            nguon.GetRequiredService<IBaoVeXacNhanDatBanh>(), phiGiao));
        return dichVu;
    }
}
