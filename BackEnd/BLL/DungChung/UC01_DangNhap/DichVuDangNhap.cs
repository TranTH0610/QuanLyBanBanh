using LoViSong.Domain;

namespace LoViSong.BLL.DungChung.UC01_DangNhap;

/// <summary>Điều phối UC-01 dùng chung cho cả bốn vai trò.</summary>
public sealed class DichVuDangNhap
{
    private readonly TaiKhoan _traCuuTaiKhoan;

    /// <summary>Nhận đối tượng tài khoản để gọi các phương thức đúng theo sơ đồ lớp.</summary>
    public DichVuDangNhap(TaiKhoan traCuuTaiKhoan)
    {
        _traCuuTaiKhoan = traCuuTaiKhoan;
    }

    /// <summary>Xác thực mật khẩu trước khi xét trạng thái; không sửa mật khẩu người dùng nhập.</summary>
    public KetQuaDangNhap DangNhap(
        string tenDangNhap,
        string matKhau)
    {
        TaiKhoan? taiKhoan = _traCuuTaiKhoan.TimTheoTen(tenDangNhap.Trim());

        if (taiKhoan is null || !taiKhoan.KiemTraMatKhau(matKhau))
        {
            return new KetQuaDangNhap(TrangThaiDangNhap.SaiThongTin);
        }

        if (!taiKhoan.KiemTraHoatDong())
        {
            return new KetQuaDangNhap(TrangThaiDangNhap.KhongHoatDong);
        }

        return new KetQuaDangNhap(TrangThaiDangNhap.ThanhCong, taiKhoan);
    }
}
