using System.Text.RegularExpressions;

namespace LoViSong.Domain;

/// <summary>Mười một thuộc tính đơn theo mục 4.3.12; các phương thức UC-06 nằm cùng lớp.</summary>
public sealed class DonHang
{
    private readonly IKhoDonHang khoDonHang;
    private List<ChiTietDon> cacChiTiet = new List<ChiTietDon>();
    public int MaDonHang { get; set; }
    public string MaDon { get; set; } = string.Empty;
    public int MaKhachHang { get; set; }
    public string TrangThaiDon { get; set; } = string.Empty;
    public string NguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNhan { get; set; } = string.Empty;
    public string DiaChiGiaoLucDat { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
    public decimal PhiGiaoHang { get; set; }
    public decimal TongCOD { get; set; }
    public DateTime ThoiDiemTao { get; set; }

    /// <summary>Nhận kho đơn; các chi tiết là quan hệ nội bộ, không phải thuộc tính/cột mới.</summary>
    public DonHang(IKhoDonHang khoLuuTru)
    {
        khoDonHang = khoLuuTru;
    }

    /// <summary>Đọc đơn theo ID cho các UC đã kiểm tra quyền tại BLL.</summary>
    public DonHang? TimTheoMaId(int maDonHang)
    {
        if (maDonHang <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }

        return khoDonHang.TimTheoMaId(maDonHang);
    }

    /// <summary>Hoàn thành đơn đang giao khi đã ghi giao thành công và thu đủ COD trong giao dịch.</summary>
    public void HoanThanh()
    {
        if (TrangThaiDon != "DANG_GIAO" || !khoDonHang.GhiKetQuaGiao(MaDonHang, "HOAN_THANH"))
        {
            throw new InvalidOperationException("Đơn không còn đang giao hoặc chưa có xác nhận thu đủ COD.");
        }

        TrangThaiDon = "HOAN_THANH";
    }

    /// <summary>Ghi giao thất bại khi đơn đang giao và có kết quả lần giao thất bại tương ứng.</summary>
    public void GhiNhanGiaoThatBai()
    {
        if (TrangThaiDon != "DANG_GIAO" || !khoDonHang.GhiKetQuaGiao(MaDonHang, "GIAO_THAT_BAI"))
        {
            throw new InvalidOperationException("Đơn không còn đang giao hoặc đã có ghi nhận thu COD.");
        }

        TrangThaiDon = "GIAO_THAT_BAI";
    }

    /// <summary>Tìm đơn theo mã và chủ sở hữu theo sơ đồ lớp, dùng cho UC-08.</summary>
    public DonHang? TimTheoMaVaKhach(string maDon, int maKhachHang)
    {
        if (string.IsNullOrWhiteSpace(maDon) || maDon.Length > 30 || maKhachHang <= 0)
        {
            throw new ArgumentException("Mã đơn hoặc khách hàng không hợp lệ.");
        }

        return khoDonHang.TimKetQua(maDon, maKhachHang, false);
    }

    /// <summary>Lấy đơn theo khách; dùng chung cho UC-08 và tra cứu khách UC-14.1.</summary>
    public List<DonHang> LayTheoKhach(int maKhachHang)
    {
        if (maKhachHang <= 0)
        {
            throw new ArgumentException("Mã khách hàng không hợp lệ.");
        }

        return khoDonHang.LayTheoKhach(maKhachHang);
    }

    /// <summary>Hủy đơn chờ xác nhận; DAL kiểm tra lại trạng thái khi ghi để tránh xung đột.</summary>
    public void HuyDon(string lyDo)
    {
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Length > 255)
        {
            throw new ArgumentException("Lý do hủy phải có từ 1 đến 255 ký tự.");
        }

        if (TrangThaiDon != "CHO_XAC_NHAN" || !khoDonHang.HuyDon(MaDonHang, MaKhachHang))
        {
            throw new InvalidOperationException("Chỉ được hủy đơn đang chờ xác nhận. Vui lòng tải lại đơn.");
        }

        // Lý do ghi vào lịch sử, không ghi đè ghi chú khách đã lưu lúc đặt.
        TrangThaiDon = "DA_HUY";
    }

    /// <summary>Kiểm tra người nhận, điện thoại và địa chỉ đúng miền dữ liệu của tài liệu.</summary>
    public bool KiemTraThongTinGiao(string nguoiNhan, string soDienThoaiNhan, string diaChi)
    {
        return !string.IsNullOrWhiteSpace(nguoiNhan) && nguoiNhan.Trim().Length <= 100
            && !string.IsNullOrWhiteSpace(soDienThoaiNhan)
            && Regex.IsMatch(soDienThoaiNhan, @"\A\+?[0-9]{9,14}\z")
            && !string.IsNullOrWhiteSpace(diaChi) && diaChi.Trim().Length <= 300;
    }

    /// <summary>Tạo đơn chờ xác nhận với thông tin người nhận chụp tại thời điểm đặt.</summary>
    public DonHang TaoDon(int maKhachHang, string nguoiNhan, string soDienThoaiNhan,
        string diaChi, string? ghiChu, decimal phiGiaoHang)
    {
        if (!KiemTraThongTinGiao(nguoiNhan, soDienThoaiNhan, diaChi) || maKhachHang <= 0
            || phiGiaoHang < 0 || phiGiaoHang > 999999999999.99m || (ghiChu?.Length ?? 0) > 255
            || string.IsNullOrWhiteSpace(MaDon) || MaDon.Length > 30)
        {
            throw new ArgumentException("Thông tin đặt bánh không hợp lệ.");
        }

        DonHang don = new DonHang(khoDonHang)
        {
            MaDon = MaDon,
            MaKhachHang = maKhachHang,
            TrangThaiDon = "CHO_XAC_NHAN",
            NguoiNhan = nguoiNhan.Trim(),
            SoDienThoaiNhan = soDienThoaiNhan,
            DiaChiGiaoLucDat = diaChi.Trim(),
            GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim(),
            PhiGiaoHang = phiGiaoHang,
            TongCOD = phiGiaoHang,
            ThoiDiemTao = DateTime.UtcNow
        };
        don.MaDonHang = khoDonHang.TaoDon(don);
        return don;
    }

    /// <summary>Tính tổng từ chính các chi tiết đã tạo và phí giao, rồi lưu trong transaction.</summary>
    public decimal TinhTongCOD()
    {
        decimal tong = PhiGiaoHang;
        foreach (ChiTietDon chiTiet in cacChiTiet)
        {
            tong += chiTiet.TinhThanhTien();
        }

        if (cacChiTiet.Count == 0 || tong > 999999999999.99m)
        {
            throw new InvalidOperationException("Chi tiết hoặc tổng COD không hợp lệ.");
        }

        khoDonHang.LuuTongCOD(MaDonHang, tong);
        TongCOD = tong;
        return tong;
    }

    /// <summary>Gắn các dòng BLL vừa tạo để tính tổng mà không đọc dòng đang khóa bằng kết nối khác.</summary>
    internal void NhanChiTiet(List<ChiTietDon> chiTietDon)
    {
        foreach (ChiTietDon chiTiet in chiTietDon)
        {
            if (chiTiet.MaDonHang != MaDonHang)
            {
                throw new InvalidOperationException("Chi tiết không thuộc đơn đang tạo.");
            }
        }

        cacChiTiet = new List<ChiTietDon>(chiTietDon);
    }
}
