using LoViSong.BLL.KhachHang.UC04_XemBanh;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.Contracts.Responses.KhachHang.UC07_GioHang;
using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.KhachHang.UC07_GioHang;

/// <summary>Điều phối giỏ thật theo chủ phiên, dùng lại bánh và hồ sơ đã triển khai.</summary>
public sealed class DichVuGioHang
{
    private readonly HoSoKhachHang khachHang;
    private readonly GioHang lopGioHang;
    private readonly MucGioHang lopMucGioHang;
    private readonly Banh lopBanh;
    private readonly DichVuXemBanh dichVuBanh;
    private readonly IKhoGioHang khoGioHang;
    private readonly IGiaoDichDuLieu giaoDich;
    private readonly IKhoTonBanh khoTonBanh;

    /// <summary>Nhận các lớp dùng chung; không sao chép thuộc tính bánh hoặc khách sang UC-07.</summary>
    public DichVuGioHang(HoSoKhachHang hoSo, GioHang gioHang, MucGioHang mucGioHang,
        Banh banh, DichVuXemBanh xemBanh, IKhoGioHang khoGio, IGiaoDichDuLieu giaoDichDuLieu,
        IKhoTonBanh khoLuuTruTon)
    {
        khachHang = hoSo;
        lopGioHang = gioHang;
        lopMucGioHang = mucGioHang;
        lopBanh = banh;
        dichVuBanh = xemBanh;
        khoGioHang = khoGio;
        giaoDich = giaoDichDuLieu;
        khoTonBanh = khoLuuTruTon;
    }

    /// <summary>Xem không tạo giỏ, không thay giá đã lưu và không giữ tồn.</summary>
    public PhanHoiGioHang XemGio(int maTaiKhoan)
    {
        HoSoKhachHang hoSo = LayChuGio(maTaiKhoan);
        GioHang? gio = lopGioHang.TimTheoKhach(hoSo.MaKhachHang);
        PhanHoiGioHang ketQua = new();
        if (gio is null)
        {
            return ketQua;
        }

        // UC-07.1: BLL gọi trực tiếp lấy mục trước khi yêu cầu giỏ tính tổng.
        List<MucGioHang> cacMuc = lopMucGioHang.LayTheoGio(gio.MaGioHang);
        gio.NhanCacMuc(cacMuc);
        Dictionary<int, PhanHoiBanh> banhTheoMa = dichVuBanh.XemDanhSach().CacBanh
            .ToDictionary(banh => banh.MaBanh);
        foreach (MucGioHang muc in cacMuc)
        {
            banhTheoMa.TryGetValue(muc.MaBanh, out PhanHoiBanh? banhCongKhai);
            Banh? banhNgungBan = banhCongKhai is null ? lopBanh.TimTheoMa(muc.MaBanh) : null;
            bool conKhaDung = banhCongKhai?.CoTheDat == true;
            int khaDung = banhCongKhai?.SoLuongKhaDung ?? 0;
            ketQua.CacMuc.Add(new PhanHoiMucGioHang
            {
                MaBanh = muc.MaBanh,
                TenBanh = banhCongKhai?.TenBanh ?? banhNgungBan?.TenBanh ?? "Bánh không còn khả dụng",
                DuongDanHinhAnh = banhCongKhai?.DuongDanHinhAnh ?? banhNgungBan?.DuongDanHinhAnh,
                SoLuong = muc.SoLuong,
                DonGiaTamTinh = muc.DonGiaTamTinh,
                ThanhTien = muc.TinhTienDong(),
                SoLuongKhaDung = khaDung,
                ConKhaDung = conKhaDung,
                CanhBao = !conKhaDung ? "Bánh hiện không còn khả dụng. Bạn có thể xóa khỏi giỏ."
                    : muc.SoLuong > khaDung ? "Số lượng trong giỏ vượt khả dụng. Vui lòng giảm số lượng." : null
            });
            ketQua.TongSoLuong += muc.SoLuong;
        }

        // Giỏ tự tính tổng trên đúng các mục đã dùng để tạo phản hồi.
        ketQua.TongTienTamTinh = gio.TinhTongTienTamTinh();
        return ketQua;
    }

    /// <summary>Lấy giá thật và giao cho GioHang xử lý tìm mục/cộng số lượng trong giao dịch.</summary>
    public PhanHoiGioHang ThemBanh(int maTaiKhoan, int maBanh, int soLuong)
    {
        return ThayDoiGio(maTaiKhoan, hoSo =>
        {
            Banh banh = lopBanh.TimTheoMa(maBanh)
                ?? throw new InvalidOperationException("Bánh hiện không còn khả dụng.");
            GioHang gio = lopGioHang.TimTheoKhach(hoSo.MaKhachHang) ?? lopGioHang;
            gio.MaKhachHang = hoSo.MaKhachHang;
            TonBanh? tonBanh = LayTon(maBanh);
            int soKhaDung = tonBanh?.TinhSoKhaDung() ?? 0;
            int soLuongDaCo = lopMucGioHang.TimMuc(gio.MaGioHang, maBanh)?.SoLuong ?? 0;
            if (banh.TrangThaiBan != "DANG_BAN")
            {
                throw new InvalidOperationException("Bánh hiện không còn khả dụng.");
            }

            KiemTraSoLuong(soLuong, (long)soLuongDaCo + soLuong, soKhaDung);
            gio.ThemBanh(maBanh, soLuong, banh.DonGiaHienHanh);
        });
    }

    /// <summary>Thay số lượng của đúng mục trong giỏ chủ phiên; giữ đơn giá tạm tính đã lưu.</summary>
    public PhanHoiGioHang DoiSoLuong(int maTaiKhoan, int maBanh, int soLuong)
    {
        return ThayDoiGio(maTaiKhoan, hoSo =>
        {
            GioHang gio = LayGioDaCo(hoSo.MaKhachHang);
            MucGioHang muc = lopMucGioHang.TimMuc(gio.MaGioHang, maBanh)
                ?? throw new KeyNotFoundException("Bánh không có trong giỏ của bạn.");
            TonBanh? tonBanh = LayTon(maBanh);
            int soKhaDung = tonBanh?.TinhSoKhaDung() ?? 0;
            KiemTraSoLuong(soLuong, soLuong, soKhaDung);
            muc.GanGioHang(gio, lopMucGioHang.LayTheoGio(gio.MaGioHang));
            muc.CapNhatSoLuong(soLuong);
        });
    }

    /// <summary>Cho phép xóa cả bánh đã ngừng bán, không thay đổi bản ghi bánh.</summary>
    public PhanHoiGioHang XoaBanh(int maTaiKhoan, int maBanh)
    {
        return ThayDoiGio(maTaiKhoan, hoSo =>
        {
            GioHang gio = LayGioDaCo(hoSo.MaKhachHang);
            MucGioHang? muc = lopMucGioHang.TimMuc(gio.MaGioHang, maBanh);
            if (muc is null)
            {
                throw new KeyNotFoundException("Bánh không có trong giỏ của bạn.");
            }

            gio.NhanCacMuc(lopMucGioHang.LayTheoGio(gio.MaGioHang));
            gio.XoaBanh(maBanh);
            gio.TinhTongTienTamTinh();
        });
    }

    /// <summary>Khóa theo khách trước khi ghi và chỉ đọc giỏ kết quả sau commit để tránh tự chờ khóa.</summary>
    private PhanHoiGioHang ThayDoiGio(int maTaiKhoan, Action<HoSoKhachHang> thaoTac)
    {
        HoSoKhachHang hoSo = LayChuGio(maTaiKhoan);
        giaoDich.ThucHien(() =>
        {
            khoGioHang.KhoaTheoKhach(hoSo.MaKhachHang);
            thaoTac(hoSo);
            return true;
        });
        return XemGio(maTaiKhoan);
    }

    /// <summary>Lấy khách ACTIVE/NORMAL từ tài khoản trong JWT, không tin mã khách do trình duyệt gửi.</summary>
    private HoSoKhachHang LayChuGio(int maTaiKhoan)
    {
        HoSoKhachHang hoSo = khachHang.TimTheoTaiKhoan(maTaiKhoan)
            ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ hoạt động của bạn.");
        if (hoSo.TrangThai != "NORMAL")
        {
            throw new UnauthorizedAccessException("Hồ sơ của bạn đang bị khóa.");
        }

        return hoSo;
    }

    /// <summary>Không tạo giỏ khi khách sửa hoặc xóa một mục chưa tồn tại.</summary>
    private GioHang LayGioDaCo(int maKhachHang)
    {
        return lopGioHang.TimTheoKhach(maKhachHang)
            ?? throw new KeyNotFoundException("Bánh không có trong giỏ của bạn.");
    }

    /// <summary>Đọc dòng tồn cho bước BLL gọi TinhSoKhaDung trong sequence trước khi thay đổi giỏ.</summary>
    private TonBanh? LayTon(int maBanh)
    {
        Dictionary<int, TonBanh> cacTon = khoTonBanh.LayTheoCacBanh(new List<int> { maBanh });
        cacTon.TryGetValue(maBanh, out TonBanh? tonBanh);
        return tonBanh;
    }

    /// <summary>Kiểm tra nhánh hợp lệ trước thông điệp ghi; Domain vẫn bảo vệ bất biến khi được gọi trực tiếp.</summary>
    private static void KiemTraSoLuong(int soLuongNhap, long soLuongCuoi, int soKhaDung)
    {
        if (soLuongNhap <= 0)
        {
            throw new ArgumentException("Số lượng phải là số nguyên dương.");
        }

        if (soLuongCuoi > int.MaxValue || soLuongCuoi > soKhaDung)
        {
            throw new InvalidOperationException("Số lượng bánh khả dụng không đủ.");
        }
    }
}
