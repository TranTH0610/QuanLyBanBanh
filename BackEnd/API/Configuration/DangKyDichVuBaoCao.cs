using LoViSong.BLL.Admin.UC12_BaoCaoThongKe;

namespace LoViSong.API.Configuration;

/// <summary>Dùng lại đăng ký Domain/DAL hiện có cho UC-12.</summary>
public static class DangKyDichVuBaoCao
{
    /// <summary>Chỉ đăng ký dịch vụ báo cáo mới theo từng yêu cầu.</summary>
    public static IServiceCollection ThemDichVuBaoCao(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<DichVuBaoCao>();
        return dichVu;
    }
}
