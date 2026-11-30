using LoViSong.BLL.Admin.UC10_DoiSoatCOD;
using LoViSong.BLL.DungChung.UC10_DoiSoatCOD;
using LoViSong.BLL.NhanVien.UC10_2_BanGiaoCOD;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Nối UC-10 vào các lớp dùng chung với cùng phạm vi giao dịch.</summary>
public static class DangKyDichVuDoiSoatCOD
{
    /// <summary>Đăng ký hai lớp mới và các dịch vụ theo tác nhân.</summary>
    public static IServiceCollection ThemDichVuDoiSoatCOD(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoDoiSoatCOD, KhoDoiSoatCOD>();
        dichVu.AddScoped<IKhoNhatKyQuanTri, KhoNhatKyQuanTri>();
        dichVu.AddScoped<DoiSoatCOD>();
        dichVu.AddScoped<NhatKyQuanTri>();
        dichVu.AddScoped<DichVuTraCuuCOD>();
        dichVu.AddScoped<DichVuBanGiaoCOD>();
        dichVu.AddScoped<DichVuKiemTraCOD>();
        return dichVu;
    }
}
