using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.KhachHang.UC02_DangKy;

/// <summary>Điều phối UC-02 bằng các phương thức của TaiKhoan và KhachHang trong sơ đồ lớp.</summary>
public sealed class DichVuDangKy
{
    private readonly TaiKhoan _taiKhoan;
    private readonly HoSoKhachHang _khachHang;
    private readonly IBamMatKhau _boBamMatKhau;
    private readonly IGiaoDichDuLieu _giaoDich;

    /// <summary>Nhận các lớp dùng chung và giao dịch để không lưu tài khoản thiếu hồ sơ.</summary>
    public DichVuDangKy(
        TaiKhoan taiKhoan,
        HoSoKhachHang khachHang,
        IBamMatKhau boBamMatKhau,
        IGiaoDichDuLieu giaoDich)
    {
        _taiKhoan = taiKhoan;
        _khachHang = khachHang;
        _boBamMatKhau = boBamMatKhau;
        _giaoDich = giaoDich;
    }

    /// <summary>Đăng ký dữ liệu đã được API kiểm tra; luôn cấp KHACH_HANG, không tự đăng nhập.</summary>
    public KetQuaDangKy DangKy(
        string tenDangNhap,
        string matKhau,
        string hoTen,
        string soDienThoai,
        string? email)
    {
        string tenDaChuanHoa = tenDangNhap.Trim();
        string? emailDaChuanHoa = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();

        if (_taiKhoan.KiemTraTrungTen(tenDaChuanHoa))
        {
            return new KetQuaDangKy(TrangThaiDangKy.TrungTen);
        }

        if (_khachHang.KiemTraTrungLienHe(emailDaChuanHoa, soDienThoai))
        {
            return new KetQuaDangKy(TrangThaiDangKy.TrungLienHe);
        }

        // Băm trước khi mở giao dịch để không giữ khóa SQL trong lúc tính mật khẩu.
        string matKhauBam = _boBamMatKhau.Bam(matKhau);
        return _giaoDich.ThucHien(() =>
        {
            TaiKhoan taiKhoanMoi = _taiKhoan.TaoTaiKhoan(tenDaChuanHoa, matKhauBam, "KHACH_HANG");
            HoSoKhachHang hoSoMoi = _khachHang.TaoHoSo(
                taiKhoanMoi.MaTaiKhoan, hoTen.Trim(), soDienThoai, emailDaChuanHoa);

            return new KetQuaDangKy(
                TrangThaiDangKy.ThanhCong,
                taiKhoanMoi.MaTaiKhoan,
                hoSoMoi.MaKhachHang,
                taiKhoanMoi.TenDangNhap);
        });
    }
}
