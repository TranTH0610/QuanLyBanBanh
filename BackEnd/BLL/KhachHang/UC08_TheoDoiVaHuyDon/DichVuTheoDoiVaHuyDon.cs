using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.KhachHang.UC08_TheoDoiVaHuyDon;

/// <summary>Điều phối UC-08 theo hình sequence 3.32–3.33; dùng chung Domain với các tác nhân.</summary>
public sealed class DichVuTheoDoiVaHuyDon
{
    private readonly HoSoKhachHang khachHang;
    private readonly DonHang lopDonHang;
    private readonly ChiTietDon lopChiTiet;
    private readonly LichSuDon lopLichSu;
    private readonly IKhoTonBanh khoTon;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các lớp và kho dùng chung, không tạo bản sao theo UC.</summary>
    public DichVuTheoDoiVaHuyDon(HoSoKhachHang khach, DonHang don, ChiTietDon chiTiet,
        LichSuDon lichSu, IKhoTonBanh ton, IGiaoDichDuLieu giaoDichDuLieu)
    {
        khachHang = khach;
        lopDonHang = don;
        lopChiTiet = chiTiet;
        lopLichSu = lichSu;
        khoTon = ton;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Lấy danh sách theo khách trong phiên, dùng lại phương thức đã có trong sơ đồ UC-14.1.</summary>
    public List<PhanHoiTomTatDon> XemDanhSach(int maTaiKhoan)
    {
        HoSoKhachHang khach = LayKhach(maTaiKhoan);
        return lopDonHang.LayTheoKhach(khach.MaKhachHang).Select(don => new PhanHoiTomTatDon
        {
            MaDon = don.MaDon,
            ThoiDiemTao = don.ThoiDiemTao,
            TongCOD = don.TongCOD,
            TrangThaiDon = don.TrangThaiDon
        }).ToList();
    }

    /// <summary>Tìm đơn đúng chủ trước khi lấy lịch sử và chi tiết; không sửa dữ liệu.</summary>
    public PhanHoiTheoDoiDon XemChiTiet(int maTaiKhoan, string maDon)
    {
        HoSoKhachHang khach = LayKhach(maTaiKhoan);
        DonHang don = lopDonHang.TimTheoMaVaKhach(maDon, khach.MaKhachHang)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng của bạn.");
        List<LichSuDon> lichSu = lopLichSu.LayTheoDon(don.MaDonHang);
        List<ChiTietDon> cacMuc = lopChiTiet.LayTheoDon(don.MaDonHang);
        return TaoPhanHoi(don, cacMuc, lichSu);
    }

    /// <summary>Đổi trạng thái → hoàn lượng → ghi lịch sử trong một giao dịch theo sequence UC-08.2.</summary>
    public void HuyDon(int maTaiKhoan, string maDon, string lyDo)
    {
        HoSoKhachHang khach = LayKhach(maTaiKhoan);
        giaoDich.ThucHien(() =>
        {
            DonHang don = lopDonHang.TimTheoMaVaKhach(maDon, khach.MaKhachHang)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng của bạn.");
            List<ChiTietDon> cacMuc = lopChiTiet.LayTheoDon(don.MaDonHang);
            if (cacMuc.Count == 0)
            {
                throw new InvalidOperationException("Đơn thiếu chi tiết. Chưa thể hủy đơn.");
            }

            don.HuyDon(lyDo);
            // Đọc hết tồn trước khi hoàn để không mở kết nối đọc lại dòng mình vừa khóa ghi.
            Dictionary<int, TonBanh> cacTon = khoTon.LayTheoCacBanh(cacMuc.Select(muc => muc.MaBanh).ToList());
            foreach (ChiTietDon muc in cacMuc.OrderBy(muc => muc.MaBanh))
            {
                if (!cacTon.TryGetValue(muc.MaBanh, out TonBanh? ton))
                {
                    throw new InvalidOperationException("Thiếu dữ liệu tồn. Giao dịch hủy đơn đã được hoàn tác.");
                }

                ton.HoanSoLuong(muc.SoLuongDat);
            }

            lopLichSu.GhiChuyenTrangThai(don.MaDonHang, "CHO_XAC_NHAN", "DA_HUY", maTaiKhoan, lyDo.Trim());
            return true;
        });
    }

    /// <summary>Xác định hồ sơ từ tài khoản đã xác thực và từ chối hồ sơ bị khóa.</summary>
    private HoSoKhachHang LayKhach(int maTaiKhoan)
    {
        HoSoKhachHang khach = khachHang.TimTheoTaiKhoan(maTaiKhoan)
            ?? throw new KeyNotFoundException("Không tìm thấy hồ sơ khách hàng.");
        if (khach.TrangThai != "NORMAL")
        {
            throw new UnauthorizedAccessException("Hồ sơ khách hàng đang bị khóa.");
        }

        return khach;
    }

    /// <summary>Ánh xạ snapshot và lịch sử sang DTO; không đọc lại tên/giá bánh hiện tại.</summary>
    private static PhanHoiTheoDoiDon TaoPhanHoi(DonHang don, List<ChiTietDon> cacMuc, List<LichSuDon> lichSu)
    {
        return new PhanHoiTheoDoiDon
        {
            DonHang = new PhanHoiDonDaDat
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
                CacMuc = cacMuc.Select(muc => new PhanHoiMucDatBanh
                {
                    MaBanh = muc.MaBanh,
                    TenBanh = muc.TenBanhLucDat,
                    DonGia = muc.DonGiaLucDat,
                    SoLuong = muc.SoLuongDat,
                    ThanhTien = muc.ThanhTien
                }).ToList()
            },
            LichSu = lichSu.Select(muc => new PhanHoiLichSuDon
            {
                TrangThaiTu = muc.TrangThaiTu,
                TrangThaiDen = muc.TrangThaiDen,
                ThoiDiemChuyen = muc.ThoiDiemChuyen,
                GhiChu = muc.GhiChu
            }).ToList()
        };
    }
}
