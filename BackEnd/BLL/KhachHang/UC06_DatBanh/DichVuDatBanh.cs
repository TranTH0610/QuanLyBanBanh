using System.Text.Json;
using LoViSong.Contracts.Requests.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.KhachHang.UC06_DatBanh;

/// <summary>Control UC-06: giữ đủ bánh → tạo đơn → chi tiết → tổng COD trong một transaction.</summary>
public sealed class DichVuDatBanh
{
    private readonly HoSoKhachHang khachHang;
    private readonly GioHang gioHang;
    private readonly MucGioHang mucGio;
    private readonly DonHang donHang;
    private readonly ChiTietDon chiTietDon;
    private readonly IKhoGioHang khoGio;
    private readonly IKhoDonHang khoDon;
    private readonly IKhoChiTietDon khoChiTiet;
    private readonly IGiaoDichDuLieu giaoDich;
    private readonly DichVuKiemTraVaGiuBanh giuBanh;
    private readonly IBaoVeXacNhanDatBanh baoVe;
    private readonly decimal phiGiaoHang;

    /// <summary>Nhận các lớp theo sơ đồ và phí cấu hình phía máy chủ.</summary>
    public DichVuDatBanh(HoSoKhachHang khach, GioHang gio, MucGioHang muc, DonHang don, ChiTietDon chiTiet,
        IKhoGioHang khoGioHang, IKhoDonHang khoDonHang, IKhoChiTietDon khoChiTietDon,
        IGiaoDichDuLieu giaoDichDuLieu, DichVuKiemTraVaGiuBanh kiemTraGiu, IBaoVeXacNhanDatBanh baoVeXacNhan,
        decimal phiGiao)
    {
        khachHang = khach;
        gioHang = gio;
        mucGio = muc;
        donHang = don;
        chiTietDon = chiTiet;
        khoGio = khoGioHang;
        khoDon = khoDonHang;
        khoChiTiet = khoChiTietDon;
        giaoDich = giaoDichDuLieu;
        giuBanh = kiemTraGiu;
        baoVe = baoVeXacNhan;
        phiGiaoHang = phiGiao;
    }

    /// <summary>Xem giá thật và tổng COD; mã ký gắn với giỏ/giá hiện tại và một mã đơn duy nhất.</summary>
    public PhanHoiXemTruocDatBanh XemTruoc(int maTaiKhoan)
    {
        HoSoKhachHang khach = LayKhach(maTaiKhoan);
        GioHang gio = LayGio(khach.MaKhachHang);
        List<MucGioHang> cacMuc = mucGio.LayTheoGio(gio.MaGioHang);
        KiemTraGioKhongRong(cacMuc);
        List<PhanHoiMucDatBanh> thongTin = giuBanh.XemTruoc(cacMuc);
        decimal tienBanh = thongTin.Sum(muc => muc.ThanhTien);
        if (tienBanh + phiGiaoHang > 999999999999.99m)
        {
            throw new InvalidOperationException("Tổng COD vượt giới hạn cho phép.");
        }

        ThongTinXacNhanDatBanh xacNhan = new()
        {
            MaTaiKhoan = maTaiKhoan,
            MaDon = "LVS" + Guid.NewGuid().ToString("N")[..24].ToUpperInvariant(),
            DauVetGio = ThongTinXacNhanDatBanh.TinhDauVet(thongTin, phiGiaoHang),
            PhiGiaoHang = phiGiaoHang,
            HetHanLuc = DateTimeOffset.UtcNow.AddMinutes(20)
        };
        return new PhanHoiXemTruocDatBanh
        {
            MaXacNhan = baoVe.Tao(JsonSerializer.Serialize(xacNhan)),
            CacMuc = thongTin,
            PhiGiaoHang = phiGiaoHang,
            TongTienBanh = tienBanh,
            TongCOD = tienBanh + phiGiaoHang
        };
    }

    /// <summary>Thực hiện đúng sequence trong một giao dịch; cùng mã xác nhận chỉ tạo một đơn.</summary>
    public PhanHoiDonDaDat DatBanh(int maTaiKhoan, YeuCauDatBanh yeuCau)
    {
        HoSoKhachHang khach = LayKhach(maTaiKhoan);
        ThongTinXacNhanDatBanh xacNhan;
        try
        {
            xacNhan = JsonSerializer.Deserialize<ThongTinXacNhanDatBanh>(baoVe.Doc(yeuCau.MaXacNhan))
                ?? throw new InvalidOperationException("Mã xác nhận không hợp lệ.");
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("Mã xác nhận không hợp lệ.");
        }

        if (xacNhan.MaTaiKhoan != maTaiKhoan || xacNhan.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new InvalidOperationException("Lần xác nhận đã hết hạn hoặc không thuộc tài khoản của bạn.");
        }

        return giaoDich.ThucHien(() =>
        {
            khoGio.KhoaTheoKhach(khach.MaKhachHang);
            DonHang? daDat = khoDon.TimKetQua(xacNhan.MaDon, khach.MaKhachHang, true);
            if (daDat is not null)
            {
                if (!CungThongTinGiao(daDat, yeuCau))
                {
                    throw new InvalidOperationException("Mã xác nhận đã dùng với thông tin giao khác.");
                }

                return TaoPhanHoi(daDat, khoChiTiet.DocKetQua(daDat.MaDonHang, true));
            }

            GioHang gio = LayGio(khach.MaKhachHang);
            List<MucGioHang> cacMuc = mucGio.LayTheoGio(gio.MaGioHang);
            KiemTraGioKhongRong(cacMuc);
            if (!donHang.KiemTraThongTinGiao(yeuCau.NguoiNhan, yeuCau.SoDienThoaiNhan, yeuCau.DiaChiDayDu))
            {
                throw new ArgumentException("Vui lòng kiểm tra thông tin người nhận, điện thoại và địa chỉ.");
            }

            List<PhanHoiMucDatBanh> daGiu = giuBanh.KiemTraVaGiu(cacMuc, xacNhan.DauVetGio, phiGiaoHang);
            donHang.MaDon = xacNhan.MaDon;
            DonHang don = donHang.TaoDon(khach.MaKhachHang, yeuCau.NguoiNhan, yeuCau.SoDienThoaiNhan,
                yeuCau.DiaChiDayDu, yeuCau.GhiChu, phiGiaoHang);
            List<ChiTietDon> cacChiTiet = new();
            foreach (PhanHoiMucDatBanh muc in daGiu)
            {
                cacChiTiet.Add(chiTietDon.TaoChiTiet(don.MaDonHang, muc.MaBanh, muc.TenBanh, muc.DonGia, muc.SoLuong));
            }

            don.NhanChiTiet(cacChiTiet);
            don.TinhTongCOD();
            khoDon.HoanTatDatDon(don, maTaiKhoan, gio.MaGioHang);
            return TaoPhanHoi(don, cacChiTiet);
        });
    }

    /// <summary>Chỉ đọc trang xác nhận đơn đã đặt của khách hiện tại, không mở chức năng danh sách/hủy UC-08.</summary>
    public PhanHoiDonDaDat XemKetQua(int maTaiKhoan, string maDon)
    {
        HoSoKhachHang khach = LayKhach(maTaiKhoan);
        DonHang don = khoDon.TimKetQua(maDon, khach.MaKhachHang, false)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn đã đặt của bạn.");
        return TaoPhanHoi(don, khoChiTiet.DocKetQua(don.MaDonHang, false));
    }

    /// <summary>Kiểm tra hồ sơ thật từ tài khoản trong JWT.</summary>
    private HoSoKhachHang LayKhach(int maTaiKhoan)
    {
        HoSoKhachHang khach = khachHang.TimTheoTaiKhoan(maTaiKhoan)
            ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ hoạt động của bạn.");
        if (khach.TrangThai != "NORMAL")
        {
            throw new UnauthorizedAccessException("Hồ sơ của bạn đang bị khóa.");
        }

        return khach;
    }

    /// <summary>Đọc giỏ thật theo chủ sở hữu, không tạo giỏ khi đặt từ dữ liệu mẫu.</summary>
    private GioHang LayGio(int maKhachHang)
    {
        return gioHang.TimTheoKhach(maKhachHang)
            ?? throw new InvalidOperationException("Giỏ bánh đang trống. Vui lòng chọn bánh trước.");
    }

    /// <summary>Không tạo đơn rỗng hoặc giữ hàng nếu giỏ không còn mục.</summary>
    private static void KiemTraGioKhongRong(List<MucGioHang> cacMuc)
    {
        if (cacMuc.Count == 0)
        {
            throw new InvalidOperationException("Giỏ bánh đang trống. Vui lòng chọn bánh trước.");
        }
    }

    /// <summary>Yêu cầu gửi lại chỉ nhận kết quả cũ khi vẫn cùng thông tin giao.</summary>
    private static bool CungThongTinGiao(DonHang don, YeuCauDatBanh yeuCau)
    {
        return don.NguoiNhan == yeuCau.NguoiNhan.Trim() && don.SoDienThoaiNhan == yeuCau.SoDienThoaiNhan
            && don.DiaChiGiaoLucDat == yeuCau.DiaChiDayDu.Trim()
            && (don.GhiChu ?? "") == (yeuCau.GhiChu?.Trim() ?? "");
    }

    /// <summary>Trả snapshot vừa lưu, không đọc lại tên hoặc giá bánh để ghi đè kết quả.</summary>
    private static PhanHoiDonDaDat TaoPhanHoi(DonHang don, List<ChiTietDon> chiTiet)
    {
        return new PhanHoiDonDaDat
        {
            MaDonHang = don.MaDonHang,
            MaDon = don.MaDon,
            TrangThaiDon = don.TrangThaiDon,
            NguoiNhan = don.NguoiNhan,
            SoDienThoaiNhan = don.SoDienThoaiNhan,
            DiaChiGiaoLucDat = don.DiaChiGiaoLucDat,
            GhiChu = don.GhiChu,
            PhiGiaoHang = don.PhiGiaoHang,
            TongCOD = don.TongCOD,
            ThoiDiemTao = don.ThoiDiemTao,
            CacMuc = chiTiet.Select(muc => new PhanHoiMucDatBanh
            {
                MaBanh = muc.MaBanh,
                TenBanh = muc.TenBanhLucDat,
                DonGia = muc.DonGiaLucDat,
                SoLuong = muc.SoLuongDat,
                ThanhTien = muc.ThanhTien
            }).ToList()
        };
    }
}
