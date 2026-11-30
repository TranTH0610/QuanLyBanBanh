using System.Text.Json;
using LoViSong.BLL.DungChung.UC15_QuanLyBanh;
using LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;
using LoViSong.Domain;

namespace LoViSong.BLL.Admin.UC15_QuanLyBanh;

/// <summary>Điều phối đúng ba sequence ghi của Admin trong giao dịch dùng chung.</summary>
public sealed class DichVuQuanLyBanh
{
    private readonly DichVuTraCuuTon traCuu;
    private readonly Banh lopBanh;
    private readonly DanhMucBanh lopDanhMuc;
    private readonly TonBanh lopTon;
    private readonly IKhoTonBanh khoTon;
    private readonly NhatKyTon nhatKyTon;
    private readonly NhatKyQuanTri nhatKyQuanTri;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các entity dùng chung; không sao chép nghiệp vụ tồn hoặc tài khoản.</summary>
    public DichVuQuanLyBanh(DichVuTraCuuTon docTon, Banh banh, DanhMucBanh danhMuc, TonBanh ton,
        IKhoTonBanh cacTon, NhatKyTon lichSuTon, NhatKyQuanTri lichSuAdmin, IGiaoDichDuLieu giaoDichDuLieu)
    {
        traCuu = docTon;
        lopBanh = banh;
        lopDanhMuc = danhMuc;
        lopTon = ton;
        khoTon = cacTon;
        nhatKyTon = lichSuTon;
        nhatKyQuanTri = lichSuAdmin;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>3.53: danh mục → trùng tên → tạo bánh → tạo tồn → nhật ký; lỗi rollback toàn bộ.</summary>
    public int ThemBanh(int maAdmin, YeuCauThemBanh yeuCau)
    {
        int maNhanVien = traCuu.KiemTraQuyen(maAdmin, "ADMIN");
        return giaoDich.ThucHien(() =>
        {
            KiemTraDanhMuc(yeuCau.MaDanhMuc);
            if (lopBanh.KiemTraTrungTen(yeuCau.TenBanh))
            {
                throw new InvalidOperationException("Tên bánh đã tồn tại.");
            }
            if (yeuCau.SoLuongBanDau < 0)
            {
                throw new ArgumentException("Tồn ban đầu phải là số nguyên không âm.");
            }
            var banh = lopBanh.TaoBanh(yeuCau.MaDanhMuc, yeuCau.TenBanh, yeuCau.DonGia, yeuCau.MoTa, yeuCau.HinhAnh);
            lopTon.KhoiTaoTon(banh.MaBanh, yeuCau.SoLuongBanDau);
            nhatKyTon.GhiBienDong(banh.MaBanh, "NHAP_THEM", yeuCau.SoLuongBanDau, "Khởi tạo tồn ban đầu", maNhanVien);
            LuuTrangThai(banh, yeuCau.TrangThaiBan);
            return banh.MaBanh;
        });
    }

    /// <summary>3.54: đọc bánh → danh mục → cập nhật thông tin → ngừng/đổi trạng thái đã duyệt.</summary>
    public void CapNhat(int maAdmin, int maBanh, ThongTinBanh yeuCau)
    {
        traCuu.KiemTraQuyen(maAdmin, "ADMIN");
        giaoDich.ThucHien(() =>
        {
            var banh = traCuu.DocBanh(maBanh);
            KiemTraDanhMuc(yeuCau.MaDanhMuc);
            banh.CapNhatThongTin(yeuCau.MaDanhMuc, yeuCau.TenBanh, yeuCau.DonGia, yeuCau.MoTa, yeuCau.HinhAnh);
            LuuTrangThai(banh, yeuCau.TrangThaiBan);
            return true;
        });
    }

    /// <summary>3.55: đọc bánh/tồn → khả dụng → điều chỉnh → nhật ký tồn → nhật ký quản trị.</summary>
    public void DieuChinh(int maAdmin, int maBanh, YeuCauDieuChinhTon yeuCau)
    {
        int maNhanVien = traCuu.KiemTraQuyen(maAdmin, "ADMIN");
        string lyDo = yeuCau.LyDo?.Trim() ?? "";
        if (yeuCau.SoLuongThayDoi == 0 || lyDo.Length == 0 || lyDo.Length > 255)
        {
            throw new ArgumentException("Lượng thay đổi phải khác 0; lý do bắt buộc, tối đa 255 ký tự.");
        }
        giaoDich.ThucHien(() =>
        {
            traCuu.DocBanh(maBanh);
            var ton = khoTon.LayTheoCacBanh(new() { maBanh }).GetValueOrDefault(maBanh)
                ?? throw new InvalidOperationException("Chưa có dữ liệu tồn. Không thể điều chỉnh.");
            int khaDungTruoc = ton.TinhSoKhaDung();
            int hienCoTruoc = ton.SoLuongHienCo;
            if (!ton.DieuChinhTon(yeuCau.SoLuongThayDoi))
            {
                throw new InvalidOperationException("Tồn mới phải đủ lượng đang giữ và không vượt giới hạn số nguyên.");
            }
            nhatKyTon.GhiBienDong(maBanh, "DIEU_CHINH", yeuCau.SoLuongThayDoi, lyDo, maNhanVien);
            nhatKyQuanTri.GhiNhatKy(maAdmin, "DIEU_CHINH_TON", "BANH", maBanh, JsonSerializer.Serialize(new
            {
                HienCoTruoc = hienCoTruoc, HienCoSau = ton.SoLuongHienCo,
                DangGiu = ton.SoLuongDangGiu, KhaDungTruoc = khaDungTruoc, LyDo = lyDo
            }));
            return true;
        });
    }

    /// <summary>Chỉ sử dụng danh mục đang hoạt động; không tạo danh mục mới trong UC-15.</summary>
    private void KiemTraDanhMuc(int maDanhMuc)
    {
        var danhMuc = lopDanhMuc.TimTheoMa(maDanhMuc);
        if (danhMuc?.TrangThai != "ACTIVE")
        {
            throw new ArgumentException("Danh mục không tồn tại hoặc đã ngừng sử dụng.");
        }
    }

    /// <summary>Ngừng bán dùng đúng NgungBan; trạng thái khác dùng bổ sung người dùng đã duyệt.</summary>
    private static void LuuTrangThai(Banh banh, string trangThai)
    {
        if (trangThai == "TAM_NGUNG")
        {
            banh.NgungBan();
        }
        else if (banh.TrangThaiBan != trangThai)
        {
            banh.DoiTrangThaiBan(trangThai);
        }
    }
}
