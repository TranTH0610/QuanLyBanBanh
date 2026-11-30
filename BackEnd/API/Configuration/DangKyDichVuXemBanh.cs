using LoViSong.BLL.KhachHang.UC04_XemBanh;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký các lớp UC-04 theo nhóm khách hàng, không tạo bản sao ở từng giao diện.</summary>
public static class DangKyDichVuXemBanh
{
    /// <summary>Nối kho đọc, các lớp Domain và lớp điều phối xem bánh.</summary>
    public static IServiceCollection ThemDichVuXemBanh(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoBanh, KhoBanh>();
        dichVu.AddScoped<IKhoDanhMucBanh, KhoDanhMucBanh>();
        dichVu.AddScoped<IKhoTonBanh, KhoTonBanh>();
        dichVu.AddScoped<Banh>();
        dichVu.AddScoped<DanhMucBanh>();
        dichVu.AddScoped<DichVuXemBanh>();
        return dichVu;
    }
}
