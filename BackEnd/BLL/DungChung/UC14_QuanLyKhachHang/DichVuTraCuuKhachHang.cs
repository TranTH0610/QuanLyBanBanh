using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.DungChung.UC14_QuanLyKhachHang;

/// <summary>UC-14.1 dùng chung cho Web nhân viên và Windows Forms Admin.</summary>
public sealed class DichVuTraCuuKhachHang
{
    private readonly HoSoKhachHang lopKhach;
    private readonly DonHang lopDon;
    private readonly TaiKhoan lopTaiKhoan;
    private readonly IKhoDoiSoatCOD khoDanhTinh;

    /// <summary>Nhận các lớp đã có và dùng lại phép xác minh hồ sơ nhân viên.</summary>
    public DichVuTraCuuKhachHang(HoSoKhachHang khach, DonHang don, TaiKhoan taiKhoan, IKhoDoiSoatCOD danhTinh)
    {
        lopKhach = khach;
        lopDon = don;
        lopTaiKhoan = taiKhoan;
        khoDanhTinh = danhTinh;
    }

    /// <summary>Sequence 3.51: tìm khách trước, lấy đơn từng khách sau khi kiểm tra quyền.</summary>
    public List<PhanHoiKhachHang> TimKiem(int maTaiKhoan, string vaiTro, string? tuKhoa)
    {
        KiemTraQuyen(maTaiKhoan, vaiTro);
        var cacKhach = lopKhach.TimKiem(tuKhoa ?? "");
        List<PhanHoiKhachHang> ketQua = new();
        foreach (var khach in cacKhach)
        {
            var taiKhoan = DocTaiKhoanKhach(khach);
            var cacDon = lopDon.LayTheoKhach(khach.MaKhachHang);
            ketQua.Add(TaoPhanHoi(khach, taiKhoan, cacDon.Count));
        }

        return ketQua;
    }

    /// <summary>Đọc đúng hồ sơ đã chọn và lịch sử đơn, kể cả tài khoản đang khóa.</summary>
    public PhanHoiHoSoKhachHang XemHoSo(int maTaiKhoan, string vaiTro, int maKhachHang)
    {
        KiemTraQuyen(maTaiKhoan, vaiTro);
        var khach = TimKhachTheoMa(maKhachHang);
        var taiKhoan = DocTaiKhoanKhach(khach);
        var cacDon = lopDon.LayTheoKhach(maKhachHang);
        return new PhanHoiHoSoKhachHang
        {
            KhachHang = TaoPhanHoi(khach, taiKhoan, cacDon.Count),
            CacDon = cacDon.Select(don => new PhanHoiTomTatDon
            {
                MaDon = don.MaDon,
                ThoiDiemTao = DateTime.SpecifyKind(don.ThoiDiemTao, DateTimeKind.Utc),
                TongCOD = don.TongCOD,
                TrangThaiDon = don.TrangThaiDon
            }).ToList()
        };
    }

    /// <summary>Kiểm tra quyền thực tế trong database, dùng lại cho thao tác Admin.</summary>
    public void KiemTraQuyen(int maTaiKhoan, string vaiTro)
    {
        if (vaiTro == "NHAN_VIEN" && khoDanhTinh.TimNhanVienTheoTaiKhoan(maTaiKhoan, vaiTro) > 0)
        {
            return;
        }
        if (vaiTro == "ADMIN")
        {
            var admin = lopTaiKhoan.TimTheoMa(maTaiKhoan);
            if (admin?.VaiTro == "ADMIN" && admin.KiemTraHoatDong())
            {
                return;
            }
        }

        throw new UnauthorizedAccessException("Chỉ nhân viên cửa hàng hoặc Admin đang hoạt động được tra cứu khách hàng.");
    }

    /// <summary>Dùng đúng TimKiem theo sequence rồi chọn mã chính xác, tránh nhầm khách có tên chứa chữ số.</summary>
    internal HoSoKhachHang TimKhachTheoMa(int maKhachHang)
    {
        if (maKhachHang <= 0)
        {
            throw new ArgumentException("Mã khách hàng không hợp lệ.");
        }

        return lopKhach.TimKiem(maKhachHang.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .SingleOrDefault(khach => khach.MaKhachHang == maKhachHang)
            ?? throw new KeyNotFoundException("Không tìm thấy khách hàng.");
    }

    /// <summary>Không coi hồ sơ có tài khoản sai vai trò là tài khoản khách hợp lệ.</summary>
    private TaiKhoan DocTaiKhoanKhach(HoSoKhachHang khach)
    {
        var taiKhoan = lopTaiKhoan.TimTheoMa(khach.MaTaiKhoan);
        if (taiKhoan?.VaiTro != "KHACH_HANG")
        {
            throw new InvalidOperationException("Hồ sơ khách không có tài khoản khách hàng hợp lệ.");
        }

        return taiKhoan;
    }

    /// <summary>Chỉ chiếu các trường liên hệ/trạng thái cần cho màn hình.</summary>
    private static PhanHoiKhachHang TaoPhanHoi(HoSoKhachHang khach, TaiKhoan taiKhoan, int soDon)
    {
        return new PhanHoiKhachHang
        {
            MaKhachHang = khach.MaKhachHang,
            HoTen = khach.HoTen,
            SoDienThoai = khach.SoDienThoai,
            Email = khach.Email,
            TrangThaiHoSo = khach.TrangThai,
            TrangThaiTaiKhoan = taiKhoan.TrangThai,
            SoDon = soDon
        };
    }
}
