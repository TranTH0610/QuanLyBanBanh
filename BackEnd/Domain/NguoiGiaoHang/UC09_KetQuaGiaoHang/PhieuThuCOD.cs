namespace LoViSong.Domain;

/// <summary>Năm thuộc tính và các phương thức UC-09 theo mục 4.3.16 của sơ đồ lớp.</summary>
public class PhieuThuCOD
{
    private readonly IKhoPhieuThuCOD khoPhieuThu;

    public int MaPhieuThu { get; set; }
    public int MaLanGiao { get; set; }
    public decimal SoTienThu { get; set; }
    public DateTime ThoiDiemThu { get; set; }
    public int MaNguoiGiaoXacNhan { get; set; }

    /// <summary>Nhận kho thu COD, dùng lại cho các UC đối soát/báo cáo sau này.</summary>
    public PhieuThuCOD(IKhoPhieuThuCOD khoLuuTru)
    {
        khoPhieuThu = khoLuuTru;
    }

    /// <summary>Tra phiếu thu theo thời điểm thu, dùng chung UC-10.1 và báo cáo UC-12.</summary>
    public List<PhieuThuCOD> LayTheoKhoangNgay(DateTime tuNgay, DateTime denNgay)
    {
        if (tuNgay > denNgay)
        {
            throw new ArgumentException("Thời điểm bắt đầu không được sau thời điểm kết thúc.");
        }

        return khoPhieuThu.LayTheoKhoangNgay(tuNgay, denNgay);
    }

    /// <summary>UC-12.2: cộng COD hợp lệ theo ngày thu; kho đã loại phiếu trùng cùng đơn.</summary>
    public decimal TongDoanhThuThucThu(DateTime tuNgay, DateTime denNgay)
    {
        List<PhieuThuCOD> cacPhieu = LayTheoKhoangNgay(tuNgay, denNgay);
        decimal tongTien = 0;
        foreach (PhieuThuCOD phieu in cacPhieu)
        {
            tongTien += phieu.SoTienThu;
        }

        return tongTien;
    }

    /// <summary>Đọc phiếu thu hợp lệ theo mã; BLL kiểm tra quyền nhân viên hoặc Admin.</summary>
    public PhieuThuCOD? TimTheoMa(int maPhieuThu)
    {
        if (maPhieuThu <= 0)
        {
            throw new ArgumentException("Mã phiếu thu không hợp lệ.");
        }

        return khoPhieuThu.TimTheoMa(maPhieuThu);
    }

    /// <summary>Kiểm tra đã ghi nhận thu cho lần giao hay chưa.</summary>
    public PhieuThuCOD? TimTheoLanGiao(int maLanGiao)
    {
        if (maLanGiao <= 0)
        {
            throw new ArgumentException("Mã lần giao không hợp lệ.");
        }

        return khoPhieuThu.TimTheoLanGiao(maLanGiao);
    }

    /// <summary>Tạo phiếu duy nhất cho lần giao thành công khi số tiền bằng tổng COD từ database.</summary>
    public PhieuThuCOD TaoPhieuThu(int maLanGiao, decimal soTienThu, int maNguoiGiaoXacNhan)
    {
        decimal? tongCOD = khoPhieuThu.LayTongCODCanThu(maLanGiao, maNguoiGiaoXacNhan);
        PhieuThuCOD phieu = new PhieuThuCOD(khoPhieuThu)
        {
            MaLanGiao = maLanGiao,
            SoTienThu = soTienThu,
            MaNguoiGiaoXacNhan = maNguoiGiaoXacNhan,
            ThoiDiemThu = DateTime.UtcNow
        };
        if (maLanGiao <= 0 || maNguoiGiaoXacNhan <= 0 || tongCOD is null || !phieu.KiemTraTienThu(tongCOD.Value))
        {
            throw new InvalidOperationException("Chưa đủ điều kiện ghi thu COD hoặc đơn đã có phiếu thu.");
        }

        phieu.MaPhieuThu = khoPhieuThu.TaoPhieuThu(phieu);
        if (phieu.MaPhieuThu <= 0)
        {
            throw new InvalidOperationException("Khoản COD đã thay đổi hoặc đã được ghi nhận.");
        }

        return phieu;
    }

    /// <summary>Tiền thực thu phải bằng tổng COD, không chấp nhận số âm hoặc phần lẻ ngoài DECIMAL(14,2).</summary>
    public bool KiemTraTienThu(decimal tongCOD)
    {
        return SoTienThu >= 0 && SoTienThu <= 999999999999.99m && decimal.Round(SoTienThu, 2) == SoTienThu
            && SoTienThu == tongCOD;
    }
}
