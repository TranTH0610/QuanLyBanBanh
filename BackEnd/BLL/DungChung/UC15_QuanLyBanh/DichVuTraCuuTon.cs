using LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.Domain;

namespace LoViSong.BLL.DungChung.UC15_QuanLyBanh;

/// <summary>Tra cứu tồn cho nhân viên và danh sách quản lý cho Admin; không ghi dữ liệu.</summary>
public sealed class DichVuTraCuuTon
{
    private readonly Banh lopBanh;
    private readonly DanhMucBanh lopDanhMuc;
    private readonly IKhoBanh khoBanh;
    private readonly IKhoDanhMucBanh khoDanhMuc;
    private readonly IKhoTonBanh khoTon;
    private readonly IKhoDoiSoatCOD khoDanhTinh;

    /// <summary>Dùng lại quyền theo tài khoản/hồ sơ và các kho đã có.</summary>
    public DichVuTraCuuTon(Banh banh, DanhMucBanh danhMuc, IKhoBanh cacBanh,
        IKhoDanhMucBanh cacDanhMuc, IKhoTonBanh ton, IKhoDoiSoatCOD danhTinh)
    {
        lopBanh = banh;
        lopDanhMuc = danhMuc;
        khoBanh = cacBanh;
        khoDanhMuc = cacDanhMuc;
        khoTon = ton;
        khoDanhTinh = danhTinh;
    }

    /// <summary>Kiểm tra tài khoản và hồ sơ thực tế; trả mã nhân viên để ghi nhật ký tồn.</summary>
    public int KiemTraQuyen(int maTaiKhoan, string vaiTro)
    {
        int maNhanVien = khoDanhTinh.TimNhanVienTheoTaiKhoan(maTaiKhoan, vaiTro);
        if (maNhanVien <= 0)
        {
            throw new UnauthorizedAccessException("Cần tài khoản và hồ sơ nhân viên/Admin đang hoạt động.");
        }
        return maNhanVien;
    }

    /// <summary>UC-15.4: tìm mã → lọc danh mục khi chọn → tính khả dụng; ngừng bán có cảnh báo.</summary>
    public PhanHoiDanhSachQuanLyBanh TraCuu(int maTaiKhoan, string vaiTro,
        string? tuKhoa, int? maBanh, int? maDanhMuc)
    {
        KiemTraQuyen(maTaiKhoan, vaiTro);
        string tu = (tuKhoa ?? "").Trim();
        if (tu.Length > 150 || maBanh <= 0 || maDanhMuc <= 0)
        {
            throw new ArgumentException("Từ khóa tối đa 150 ký tự; mã bánh/danh mục phải dương.");
        }
        List<Banh> cacBanh;
        if (maBanh.HasValue)
        {
            cacBanh = new() { DocBanh(maBanh.Value) };
        }
        else
        {
            cacBanh = khoBanh.LayQuanLy(tu);
        }
        if (maDanhMuc.HasValue)
        {
            if (lopDanhMuc.TimTheoMa(maDanhMuc.Value) is null)
            {
                throw new KeyNotFoundException("Danh mục không tồn tại.");
            }
            // Giữ đúng bên gọi BLL → Banh.LocTheoDanhMuc trong sequence 3.56.
            var cacMa = lopBanh.LocTheoDanhMuc(maDanhMuc.Value).Select(banh => banh.MaBanh).ToHashSet();
            // Tra cứu nội bộ vẫn giữ bánh ngừng bán của danh mục để hiển thị cảnh báo theo đặc tả.
            cacBanh = cacBanh.Where(banh => cacMa.Contains(banh.MaBanh)
                || banh.MaDanhMuc == maDanhMuc.Value && banh.TrangThaiBan == "TAM_NGUNG").ToList();
        }
        if (maBanh.HasValue && tu.Length > 0)
        {
            cacBanh = cacBanh.Where(banh => banh.TenBanh.Contains(tu, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        var cacTon = khoTon.LayTheoCacBanh(cacBanh.Select(banh => banh.MaBanh).ToList());
        var cacDanhMuc = khoDanhMuc.LayDangHoatDong();
        var maDanhMucDangDung = cacDanhMuc.Select(danhMuc => danhMuc.MaDanhMuc).ToHashSet();
        return new PhanHoiDanhSachQuanLyBanh
        {
            CacBanh = cacBanh.Select(banh => ChieuThongTin(banh, cacTon.GetValueOrDefault(banh.MaBanh),
                maDanhMucDangDung.Contains(banh.MaDanhMuc))).ToList(),
            CacDanhMuc = cacDanhMuc.Select(danhMuc => new PhanHoiDanhMucBanh
            {
                MaDanhMuc = danhMuc.MaDanhMuc, TenDanhMuc = danhMuc.TenDanhMuc
            }).ToList()
        };
    }

    /// <summary>Đọc bằng phương thức Domain; khi có giao dịch DAL khóa bản hiện tại.</summary>
    internal Banh DocBanh(int maBanh)
    {
        return lopBanh.TimTheoMa(maBanh) ?? throw new KeyNotFoundException("Bánh không tồn tại.");
    }

    /// <summary>Không suy diễn tồn bằng 0 khi chưa có dữ liệu tồn hợp lệ.</summary>
    internal static PhanHoiQuanLyBanh ChieuThongTin(Banh banh, TonBanh? ton, bool danhMucHoatDong)
    {
        int? khaDung = ton?.TinhSoKhaDung();
        return new PhanHoiQuanLyBanh
        {
            MaBanh = banh.MaBanh, MaDanhMuc = banh.MaDanhMuc, TenBanh = banh.TenBanh,
            DonGiaHienHanh = banh.DonGiaHienHanh, MoTa = banh.MoTa, DuongDanHinhAnh = banh.DuongDanHinhAnh,
            TrangThaiBan = banh.TrangThaiBan, SoLuongHienCo = ton?.SoLuongHienCo,
            SoLuongDangGiu = ton?.SoLuongDangGiu, SoLuongKhaDung = khaDung,
            CanhBao = ton is null ? "Chưa có dữ liệu tồn đã kiểm chứng."
                : !danhMucHoatDong ? "Danh mục đã ngừng sử dụng."
                : banh.TrangThaiBan == "TAM_NGUNG" ? "Bánh đã ngừng bán."
                : banh.TrangThaiBan == "HET_HANG" || khaDung == 0 ? "Bánh chưa sẵn sàng để bán." : ""
        };
    }
}
