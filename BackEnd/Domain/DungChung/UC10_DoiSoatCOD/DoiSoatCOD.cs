namespace LoViSong.Domain;

/// <summary>Bảy thuộc tính và bốn phương thức theo mục 4.3.17, cùng một file lớp.</summary>
public class DoiSoatCOD
{
    private readonly IKhoDoiSoatCOD khoDoiSoat;

    public int MaDoiSoat { get; set; }
    public int MaPhieuThu { get; set; }
    public decimal SoTienBanGiao { get; set; }
    public string KetQuaDoiSoat { get; set; } = string.Empty;
    public string? HuongXuLy { get; set; }
    public DateTime ThoiDiemDoiSoat { get; set; }
    public int MaNguoiDoiSoat { get; set; }

    /// <summary>Nhận kho kỹ thuật dùng chung cho Web nhân viên và Desktop Admin.</summary>
    public DoiSoatCOD(IKhoDoiSoatCOD khoLuuTru)
    {
        khoDoiSoat = khoLuuTru;
    }

    /// <summary>Tìm ghi nhận của phiếu thu đã được BLL kiểm tra quyền.</summary>
    public DoiSoatCOD? TimTheoPhieu(int maPhieuThu)
    {
        if (maPhieuThu <= 0)
        {
            throw new ArgumentException("Mã phiếu thu không hợp lệ.");
        }

        return khoDoiSoat.TimTheoPhieu(maPhieuThu);
    }

    /// <summary>Ghi số tiền cửa hàng thực nhận, kết quả đúng chênh lệch và không tạo bản ghi thứ hai.</summary>
    public DoiSoatCOD GhiNhanBanGiao(int maPhieuThu, decimal soTienBanGiao, int maNguoiDoiSoat)
    {
        if (maPhieuThu <= 0 || maNguoiDoiSoat <= 0 || soTienBanGiao < 0
            || soTienBanGiao > 999999999999.99m || decimal.Round(soTienBanGiao, 2) != soTienBanGiao)
        {
            throw new ArgumentException("Thông tin bàn giao hoặc số tiền không hợp lệ.");
        }

        decimal soTienDaThu = khoDoiSoat.LaySoTienDaThu(maPhieuThu)
            ?? throw new InvalidOperationException("Phiếu thu chưa đủ điều kiện bàn giao.");
        DoiSoatCOD doiSoat = new DoiSoatCOD(khoDoiSoat)
        {
            MaPhieuThu = maPhieuThu,
            SoTienBanGiao = soTienBanGiao,
            MaNguoiDoiSoat = maNguoiDoiSoat,
            ThoiDiemDoiSoat = DateTime.UtcNow
        };
        decimal chenhLech = doiSoat.TinhChenhLech(soTienDaThu);
        doiSoat.KetQuaDoiSoat = chenhLech == 0 ? "DU_TIEN" : chenhLech < 0 ? "THIEU_TIEN" : "THUA_TIEN";
        doiSoat.HuongXuLy = chenhLech == 0 ? null : "Chờ Admin kiểm tra chênh lệch bàn giao.";
        doiSoat.MaDoiSoat = khoDoiSoat.GhiNhanBanGiao(doiSoat);
        if (doiSoat.MaDoiSoat <= 0)
        {
            throw new InvalidOperationException("Khoản COD đã được bàn giao hoặc dữ liệu vừa thay đổi.");
        }

        return doiSoat;
    }

    /// <summary>Tính bàn giao trừ đã thu: âm là thiếu, dương là thừa; không sửa tiền trong phiếu thu.</summary>
    public decimal TinhChenhLech(decimal soTienDaThu)
    {
        if (soTienDaThu < 0 || soTienDaThu > 999999999999.99m)
        {
            throw new ArgumentException("Số tiền đã thu không hợp lệ.");
        }

        return SoTienBanGiao - soTienDaThu;
    }

    /// <summary>Admin chỉ thay kết quả/hướng xử lý; giữ nguyên tiền bàn giao và bắt buộc ghi chú khi lệch/đang xử lý.</summary>
    public void CapNhatKetQua(string ketQua, string huongXuLy, int maNguoiDoiSoat)
    {
        decimal soTienDaThu = khoDoiSoat.LaySoTienDaThu(MaPhieuThu)
            ?? throw new InvalidOperationException("Phiếu thu không còn hợp lệ.");
        decimal chenhLech = TinhChenhLech(soTienDaThu);
        string ketQuaThucTe = chenhLech == 0 ? "DU_TIEN" : chenhLech < 0 ? "THIEU_TIEN" : "THUA_TIEN";
        if (maNguoiDoiSoat <= 0 || (ketQua != ketQuaThucTe && ketQua != "DANG_XU_LY")
            || huongXuLy.Length > 255 || ((chenhLech != 0 || ketQua == "DANG_XU_LY") && string.IsNullOrWhiteSpace(huongXuLy)))
        {
            throw new ArgumentException("Kết quả phải khớp số tiền; chênh lệch hoặc đang xử lý cần hướng xử lý, tối đa 255 ký tự.");
        }

        DateTime thoiDiemMoi = DateTime.UtcNow;
        if (thoiDiemMoi <= ThoiDiemDoiSoat)
        {
            thoiDiemMoi = ThoiDiemDoiSoat.AddTicks(1);
        }
        string? ghiChu = string.IsNullOrWhiteSpace(huongXuLy) ? null : huongXuLy.Trim();
        if (!khoDoiSoat.CapNhatKetQua(MaDoiSoat, ketQua, ghiChu, maNguoiDoiSoat, ThoiDiemDoiSoat, thoiDiemMoi))
        {
            throw new InvalidOperationException("Khoản đối soát vừa được cập nhật. Vui lòng tải lại.");
        }

        KetQuaDoiSoat = ketQua;
        HuongXuLy = ghiChu;
        MaNguoiDoiSoat = maNguoiDoiSoat;
        ThoiDiemDoiSoat = thoiDiemMoi;
    }
}
