using LoViSong.BLL.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.API.Configuration;

/// <summary>Đăng ký UC-08, dùng lại các kho đơn/chi tiết/tồn đã đăng ký cho UC-06.</summary>
public static class DangKyDichVuTheoDoiVaHuyDon
{
    /// <summary>Giữ cùng phạm vi request để đổi đơn, tồn và lịch sử dùng chung transaction.</summary>
    public static IServiceCollection ThemDichVuTheoDoiVaHuyDon(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<IKhoLichSuDon, KhoLichSuDon>();
        dichVu.AddScoped<LichSuDon>();
        dichVu.AddScoped<DichVuTheoDoiVaHuyDon>();
        return dichVu;
    }
}
