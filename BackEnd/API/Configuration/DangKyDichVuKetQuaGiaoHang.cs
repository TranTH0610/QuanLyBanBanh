using LoViSong.BLL.NguoiGiaoHang.UC09_KetQuaGiaoHang;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký UC-09 dùng lại đơn/chi tiết/tồn/lịch sử trong cùng request.</summary>
public static class DangKyDichVuKetQuaGiaoHang
{
    /// <summary>Đăng ký lớp mới, không sao chép các lớp Domain đã có.</summary>
    public static IServiceCollection ThemDichVuKetQuaGiaoHang(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoLanGiao, KhoLanGiao>();
        dichVu.AddScoped<IKhoPhieuThuCOD, KhoPhieuThuCOD>();
        dichVu.AddScoped<LanGiao>();
        dichVu.AddScoped<PhieuThuCOD>();
        dichVu.AddScoped<DichVuKetQuaGiaoHang>();
        return dichVu;
    }
}
