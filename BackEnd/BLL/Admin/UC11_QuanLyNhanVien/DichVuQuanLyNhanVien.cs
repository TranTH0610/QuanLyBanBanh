using HoSoNhanVien = LoViSong.Domain.NhanVien;
using System.Text.Json;
using LoViSong.BLL.KhachHang.UC02_DangKy;
using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.Admin.UC11_QuanLyNhanVien;
using LoViSong.Domain;

namespace LoViSong.BLL.Admin.UC11_QuanLyNhanVien;

/// <summary>Điều phối ba sequence UC-11; dùng lại tài khoản, băm và nhật ký đã có.</summary>
public sealed class DichVuQuanLyNhanVien
{
    private readonly HoSoNhanVien lopNhanVien;
    private readonly TaiKhoan lopTaiKhoan;
    private readonly NhatKyQuanTri lopNhatKy;
    private readonly IKhoNhanVien khoNhanVien;
    private readonly IBamMatKhau boBam;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các lớp dùng chung và cùng phạm vi giao dịch.</summary>
    public DichVuQuanLyNhanVien(HoSoNhanVien nhanVien, TaiKhoan taiKhoan, NhatKyQuanTri nhatKy,
        IKhoNhanVien kho, IBamMatKhau bamMatKhau, IGiaoDichDuLieu giaoDichDuLieu)
    {
        lopNhanVien = nhanVien;
        lopTaiKhoan = taiKhoan;
        lopNhatKy = nhatKy;
        khoNhanVien = kho;
        boBam = bamMatKhau;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>UC-11.1: lấy danh sách hồ sơ trước rồi đọc tài khoản tương ứng.</summary>
    public List<PhanHoiNhanVien> LayDanhSach(int maAdmin, string? tuKhoa)
    {
        KiemTraAdmin(maAdmin);
        string tuKhoaDaChuanHoa = tuKhoa?.Trim() ?? "";
        if (tuKhoaDaChuanHoa.Length > 150)
        {
            throw new ArgumentException("Từ khóa tối đa 150 ký tự.");
        }

        List<HoSoNhanVien> cacNhanVien = lopNhanVien.LayDanhSach("");
        List<PhanHoiNhanVien> ketQua = new();
        foreach (HoSoNhanVien nhanVien in cacNhanVien)
        {
            TaiKhoan? taiKhoan = lopTaiKhoan.TimTheoMa(nhanVien.MaTaiKhoan);
            if (taiKhoan is null)
            {
                throw new InvalidOperationException("Hồ sơ nhân viên thiếu tài khoản liên kết.");
            }

            var thongTin = TaoPhanHoi(nhanVien, taiKhoan);
            if ((thongTin.HoTen + " " + thongTin.SoDienThoai + " " + thongTin.TenDangNhap)
                .Contains(tuKhoaDaChuanHoa, StringComparison.OrdinalIgnoreCase))
            {
                ketQua.Add(thongTin);
            }
        }

        return ketQua;
    }

    /// <summary>Đọc hồ sơ và tài khoản hiện tại trước khi mở form sửa/khóa.</summary>
    public PhanHoiNhanVien XemChiTiet(int maAdmin, int maNhanVien)
    {
        KiemTraAdmin(maAdmin);
        HoSoNhanVien nhanVien = lopNhanVien.TimTheoMa(maNhanVien)
            ?? throw new KeyNotFoundException("Không tìm thấy nhân viên.");
        TaiKhoan taiKhoan = lopTaiKhoan.TimTheoMa(nhanVien.MaTaiKhoan)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản nhân viên.");
        KiemTraDoiTuong(nhanVien, taiKhoan);
        return TaoPhanHoi(nhanVien, taiKhoan);
    }

    /// <summary>UC-11.2: kiểm tra trùng → tạo tài khoản → hồ sơ → nhật ký; lỗi rollback cả ba.</summary>
    public PhanHoiNhanVien TaoMoi(int maAdmin, YeuCauTaoNhanVien yeuCau)
    {
        KiemTraAdmin(maAdmin);
        string tenDangNhap = yeuCau.TenDangNhap.Trim();
        if (tenDangNhap.Length is < 1 or > 50 || yeuCau.MatKhau.Length < 8)
        {
            throw new ArgumentException("Tên đăng nhập tối đa 50 ký tự, mật khẩu tối thiểu 8 ký tự.");
        }
        if (lopTaiKhoan.KiemTraTrungTen(tenDangNhap))
        {
            throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");
        }

        string vaiTro = LayVaiTroTuLoai(yeuCau.LoaiNhanVien);
        string matKhauBam = boBam.Bam(yeuCau.MatKhau);
        return giaoDich.ThucHien(() =>
        {
            TaiKhoan taiKhoan = lopTaiKhoan.TaoTaiKhoan(tenDangNhap, matKhauBam, vaiTro);
            HoSoNhanVien nhanVien = lopNhanVien.TaoHoSo(taiKhoan.MaTaiKhoan,
                yeuCau.HoTen, yeuCau.LoaiNhanVien, yeuCau.SoDienThoai);
            PhanHoiNhanVien ketQua = TaoPhanHoi(nhanVien, taiKhoan);
            lopNhatKy.GhiNhatKy(maAdmin, "TAO_NHAN_VIEN", "NHAN_VIEN", nhanVien.MaNhanVien,
                JsonSerializer.Serialize(new { Sau = ketQua }));
            return ketQua;
        });
    }

    /// <summary>UC-11.3: tìm hồ sơ/tài khoản → sửa → đổi quyền/trạng thái khi cần → nhật ký.</summary>
    public void CapNhat(int maAdmin, int maNhanVien, YeuCauCapNhatNhanVien yeuCau)
    {
        KiemTraAdmin(maAdmin);
        giaoDich.ThucHien(() =>
        {
            HoSoNhanVien nhanVien = lopNhanVien.TimTheoMa(maNhanVien)
                ?? throw new KeyNotFoundException("Không tìm thấy nhân viên.");
            TaiKhoan taiKhoan = lopTaiKhoan.TimTheoMa(nhanVien.MaTaiKhoan)
                ?? throw new KeyNotFoundException("Không tìm thấy tài khoản nhân viên.");
            KiemTraDoiTuong(nhanVien, taiKhoan);
            string vaiTroMoi = LayVaiTroTuLoai(yeuCau.LoaiNhanVien);
            bool doiVaiTro = vaiTroMoi != taiKhoan.VaiTro;
            bool doiTrangThai = yeuCau.TrangThaiTaiKhoan != taiKhoan.TrangThai;
            if (doiTrangThai && yeuCau.TrangThaiTaiKhoan is not ("ACTIVE" or "LOCKED"))
            {
                throw new ArgumentException("UC-11 chỉ cho phép khóa hoặc mở tài khoản.");
            }

            if ((doiVaiTro || doiTrangThai && yeuCau.TrangThaiTaiKhoan == "LOCKED")
                && khoNhanVien.CoPhanCongDangGiao(maNhanVien))
            {
                throw new InvalidOperationException("Nhân viên còn phân công đang giao. Cần xử lý phân công trước khi khóa hoặc đổi vai trò.");
            }

            PhanHoiNhanVien truoc = TaoPhanHoi(nhanVien, taiKhoan);
            nhanVien.CapNhatHoSo(yeuCau.HoTen, yeuCau.LoaiNhanVien, yeuCau.SoDienThoai);
            if (doiVaiTro)
            {
                taiKhoan.DoiVaiTro(vaiTroMoi);
            }
            if (doiTrangThai)
            {
                taiKhoan.DoiTrangThai(yeuCau.TrangThaiTaiKhoan);
                // Trạng thái làm việc được DAL đồng bộ cùng thao tác khóa/mở tài khoản.
                nhanVien.TrangThai = yeuCau.TrangThaiTaiKhoan == "ACTIVE" ? "ACTIVE" : "INACTIVE";
            }

            lopNhatKy.GhiNhatKy(maAdmin, "CAP_NHAT_NHAN_VIEN", "NHAN_VIEN", maNhanVien,
                JsonSerializer.Serialize(new { Truoc = truoc, Sau = TaoPhanHoi(nhanVien, taiKhoan) }));
            return true;
        });
    }

    /// <summary>Kiểm tra tài khoản thực tế để phiên Admin đã khóa không được tiếp tục thao tác.</summary>
    private void KiemTraAdmin(int maAdmin)
    {
        TaiKhoan? admin = lopTaiKhoan.TimTheoMa(maAdmin);
        if (admin?.VaiTro != "ADMIN" || !admin.KiemTraHoatDong())
        {
            throw new UnauthorizedAccessException("Chỉ Admin đang hoạt động được quản lý nhân viên.");
        }
    }

    /// <summary>Không dùng UC-11 để sửa tài khoản Admin hoặc khách hàng.</summary>
    private static void KiemTraDoiTuong(HoSoNhanVien nhanVien, TaiKhoan taiKhoan)
    {
        if (nhanVien.LoaiNhanVien is not ("CUA_HANG" or "GIAO_HANG")
            || taiKhoan.VaiTro is not ("NHAN_VIEN" or "GIAO_HANG"))
        {
            throw new UnauthorizedAccessException("UC-11 chỉ quản lý nhân viên cửa hàng và người giao hàng.");
        }
    }

    /// <summary>Giữ ánh xạ loại hồ sơ và quyền đăng nhập nhất quán.</summary>
    private static string LayVaiTroTuLoai(string loaiNhanVien)
    {
        return loaiNhanVien switch
        {
            "CUA_HANG" => "NHAN_VIEN",
            "GIAO_HANG" => "GIAO_HANG",
            _ => throw new ArgumentException("Chỉ được chọn nhân viên cửa hàng hoặc người giao hàng.")
        };
    }

    /// <summary>Chỉ trả dữ liệu cần cho màn hình, loại mật khẩu khỏi phản hồi/nhật ký.</summary>
    private static PhanHoiNhanVien TaoPhanHoi(HoSoNhanVien nhanVien, TaiKhoan taiKhoan)
    {
        return new PhanHoiNhanVien
        {
            MaNhanVien = nhanVien.MaNhanVien,
            MaTaiKhoan = taiKhoan.MaTaiKhoan,
            HoTen = nhanVien.HoTen,
            SoDienThoai = nhanVien.SoDienThoai,
            LoaiNhanVien = nhanVien.LoaiNhanVien,
            TenDangNhap = taiKhoan.TenDangNhap,
            VaiTro = taiKhoan.VaiTro,
            TrangThaiNhanVien = nhanVien.TrangThai,
            TrangThaiTaiKhoan = taiKhoan.TrangThai
        };
    }
}
