using LoViSong.BLL.NhanVien.UC13_QuanLyDonHang;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Nối UC-13 với các entity và kho dùng chung đã có.</summary>
public static class DangKyDichVuQuanLyDon
{
    /// <summary>Chỉ đăng ký nhật ký tồn mới và dịch vụ xử lý của nhân viên.</summary>
    public static IServiceCollection ThemDichVuQuanLyDon(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoNhatKyTon, KhoNhatKyTon>();
        dichVu.AddScoped<NhatKyTon>();
        dichVu.AddScoped<DichVuQuanLyDon>();
        return dichVu;
    }
}
