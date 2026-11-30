using LoViSong.Contracts.Requests.Admin.UC12_BaoCaoThongKe;
using LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;
using LoViSong.Domain;

namespace LoViSong.BLL.Admin.UC12_BaoCaoThongKe;

/// <summary>Điều phối ba sequence UC-12 bằng các lớp Domain dùng chung.</summary>
public sealed class DichVuBaoCao
{
    private readonly TaiKhoan lopTaiKhoan;
    private readonly DonHang lopDon;
    private readonly PhieuThuCOD lopPhieu;
    private readonly ChiTietDon lopChiTiet;
    private readonly Banh lopBanh;

    /// <summary>Nhận các lớp đã có, không tạo bản sao đơn/chi tiết/phiếu/bánh cho báo cáo.</summary>
    public DichVuBaoCao(TaiKhoan taiKhoan, DonHang don, PhieuThuCOD phieu, ChiTietDon chiTiet, Banh banh)
    {
        lopTaiKhoan = taiKhoan;
        lopDon = don;
        lopPhieu = phieu;
        lopChiTiet = chiTiet;
        lopBanh = banh;
    }

    /// <summary>Chỉ Admin còn hoạt động được đọc báo cáo; sai khoảng ngày dừng trước truy vấn.</summary>
    public PhanHoiBaoCao XemBaoCao(int maAdmin, YeuCauBaoCao yeuCau)
    {
        TaiKhoan? admin = lopTaiKhoan.TimTheoMa(maAdmin);
        if (admin?.VaiTro != "ADMIN" || !admin.KiemTraHoatDong())
        {
            throw new UnauthorizedAccessException("Chỉ Admin đang hoạt động được xem báo cáo.");
        }
        if (!yeuCau.TuNgay.HasValue || !yeuCau.DenNgay.HasValue
            || yeuCau.TuNgay > yeuCau.DenNgay || yeuCau.SoKetQua <= 0)
        {
            throw new ArgumentException("Khoảng ngày hoặc số kết quả báo cáo không hợp lệ.");
        }

        DateTime tuNgay = yeuCau.TuNgay.Value.UtcDateTime;
        DateTime denNgay = yeuCau.DenNgay.Value.UtcDateTime;
        PhanHoiBaoCao ketQua = new();
        TongHopDon(tuNgay, denNgay, ketQua);
        TongHopDoanhThu(tuNgay, denNgay, ketQua);
        TongHopBanh(tuNgay, denNgay, yeuCau.SoKetQua, ketQua);
        return ketQua;
    }

    /// <summary>Sequence 3.43: lọc theo ngày tạo trước, sau đó đếm theo trạng thái.</summary>
    private void TongHopDon(DateTime tuNgay, DateTime denNgay, PhanHoiBaoCao ketQua)
    {
        var cacDon = lopDon.LocTheoThoiGian(tuNgay, denNgay, "");
        var soDon = lopDon.DemTheoTrangThai(tuNgay, denNgay);
        ketQua.TongDonTaoTrongKy = cacDon.Count;
        foreach (string trangThai in new[] { "CHO_XAC_NHAN", "DA_XAC_NHAN", "DANG_LAM", "DANG_GIAO",
            "GIAO_THAT_BAI", "HOAN_THANH", "DA_HUY", "TU_CHOI" })
        {
            ketQua.DonTheoTrangThai[trangThai] = soDon.GetValueOrDefault(trangThai);
        }
    }

    /// <summary>Sequence 3.44: đơn hoàn thành → phiếu thu trong kỳ → tổng COD; không đọc đối soát.</summary>
    private void TongHopDoanhThu(DateTime tuNgay, DateTime denNgay, PhanHoiBaoCao ketQua)
    {
        // Không giới hạn ngày tạo ở bước lấy đơn hoàn thành: đơn tạo trước kỳ vẫn có thể thu trong kỳ.
        var donHoanThanh = lopDon.LocTheoThoiGian(DateTime.MinValue, DateTime.MaxValue, "HOAN_THANH");
        var cacPhieu = lopPhieu.LayTheoKhoangNgay(tuNgay, denNgay);
        if (donHoanThanh.Count > 0 && cacPhieu.Count > 0)
        {
            ketQua.SoDonDaThuCOD = cacPhieu.Count;
            ketQua.DoanhThuThucThu = lopPhieu.TongDoanhThuThucThu(tuNgay, denNgay);
        }
    }

    /// <summary>Sequence 3.45: chi tiết thực bán → xếp hạng → tìm tên bánh kể cả đã ngừng bán.</summary>
    private void TongHopBanh(DateTime tuNgay, DateTime denNgay, int soKetQua, PhanHoiBaoCao ketQua)
    {
        var cacChiTiet = lopChiTiet.LayChiTietDaBan(tuNgay, denNgay);
        var xepHang = lopChiTiet.ThongKeBanChay(tuNgay, denNgay, soKetQua);
        ketQua.TongSoBanhDaBan = cacChiTiet.Sum(dong => (long)dong.SoLuongDat);
        foreach (var muc in xepHang)
        {
            Banh? banh = lopBanh.TimTheoMa(muc.Key);
            ketQua.BanhBanChay.Add(new PhanHoiBanhBanChay
            {
                MaBanh = muc.Key,
                TenBanh = banh?.TenBanh ?? cacChiTiet.First(dong => dong.MaBanh == muc.Key).TenBanhLucDat,
                SoLuongDaBan = muc.Value,
                DoanhSoBanh = cacChiTiet.Where(dong => dong.MaBanh == muc.Key).Sum(dong => dong.ThanhTien)
            });
        }
    }
}
