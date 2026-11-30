using LoViSong.BLL.KhachHang.UC05_TimKiemBanh;

namespace LoViSong.API.Configuration;

/// <summary>Nối UC-05 với lớp Banh và các kho dùng chung đã có ở UC-04.</summary>
public static class DangKyDichVuTimKiemBanh
{
    /// <summary>Chỉ đăng ký dịch vụ riêng UC-05; không sao chép kho hoặc Domain.</summary>
    public static IServiceCollection ThemDichVuTimKiemBanh(this IServiceCollection dichVu)
    {
        dichVu.AddScoped<DichVuTimKiemBanh>();
        return dichVu;
    }
}
