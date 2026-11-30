using System.Text.Json;
using LoViSong.BLL.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Requests.Admin.UC14_QuanLyKhachHang;
using LoViSong.Domain;

namespace LoViSong.BLL.Admin.UC14_QuanLyKhachHang;

/// <summary>UC-14.2: chỉ Admin khóa/mở; đồng bộ hồ sơ và nhật ký cùng giao dịch.</summary>
public sealed class DichVuKhoaMoKhachHang
{
    private readonly DichVuTraCuuKhachHang traCuu;
    private readonly TaiKhoan lopTaiKhoan;
    private readonly NhatKyQuanTri lopNhatKy;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các dịch vụ dùng chung, không thêm entity hoặc cơ chế phiên bản.</summary>
    public DichVuKhoaMoKhachHang(DichVuTraCuuKhachHang docKhach, TaiKhoan taiKhoan, NhatKyQuanTri nhatKy, IGiaoDichDuLieu giaoDichDuLieu)
    {
        traCuu = docKhach;
        lopTaiKhoan = taiKhoan;
        lopNhatKy = nhatKy;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Sequence 3.52: tìm khách → tài khoản → đổi trạng thái → nhật ký; lỗi rollback toàn bộ.</summary>
    public void DoiTrangThai(int maAdmin, int maKhachHang, YeuCauKhoaMoKhachHang yeuCau)
    {
        traCuu.KiemTraQuyen(maAdmin, "ADMIN");
        string lyDo = yeuCau.LyDo?.Trim() ?? "";
        if (!yeuCau.KhoaTaiKhoan.HasValue || lyDo.Length > 255
            || yeuCau.KhoaTaiKhoan.Value && string.IsNullOrWhiteSpace(lyDo))
        {
            throw new ArgumentException("Khóa tài khoản cần lý do, tối đa 255 ký tự.");
        }

        giaoDich.ThucHien(() =>
        {
            var khach = traCuu.TimKhachTheoMa(maKhachHang);
            var taiKhoan = lopTaiKhoan.TimTheoMa(khach.MaTaiKhoan)
                ?? throw new KeyNotFoundException("Không tìm thấy tài khoản khách.");
            if (taiKhoan.VaiTro != "KHACH_HANG")
            {
                throw new UnauthorizedAccessException("Chỉ được khóa/mở tài khoản khách hàng.");
            }
            string trangThaiMoi = yeuCau.KhoaTaiKhoan.Value ? "LOCKED" : "ACTIVE";
            if (taiKhoan.TrangThai != yeuCau.TrangThaiTaiKhoanDaDoc || khach.TrangThai != yeuCau.TrangThaiHoSoDaDoc
                || taiKhoan.TrangThai == trangThaiMoi)
            {
                throw new InvalidOperationException("Trạng thái khách đã thay đổi. Vui lòng tải lại hồ sơ trước khi xác nhận.");
            }

            var truoc = new { TaiKhoan = taiKhoan.TrangThai, HoSo = khach.TrangThai };
            taiKhoan.DoiTrangThai(trangThaiMoi);
            lopNhatKy.GhiNhatKy(maAdmin, yeuCau.KhoaTaiKhoan.Value ? "KHOA_KHACH_HANG" : "MO_KHACH_HANG",
                "KHACH_HANG", maKhachHang, JsonSerializer.Serialize(new
                {
                    Truoc = truoc,
                    Sau = new { TaiKhoan = trangThaiMoi, HoSo = yeuCau.KhoaTaiKhoan.Value ? "BLOCKED" : "NORMAL" },
                    LyDo = lyDo
                }));
            return true;
        });
    }
}
