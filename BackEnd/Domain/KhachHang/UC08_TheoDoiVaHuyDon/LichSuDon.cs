namespace LoViSong.Domain;

/// <summary>Bảy thuộc tính và hai phương thức theo mục 4.3.14 của tài liệu.</summary>
public class LichSuDon
{
    private readonly IKhoLichSuDon khoLichSu;

    public int MaLichSuDon { get; set; }
    public int MaDonHang { get; set; }
    public string? TrangThaiTu { get; set; }
    public string TrangThaiDen { get; set; } = string.Empty;
    public DateTime ThoiDiemChuyen { get; set; }
    public int? MaNguoiThucHien { get; set; }
    public string? GhiChu { get; set; }

    /// <summary>Nhận kho lịch sử dùng chung; nullable theo schema đã chốt.</summary>
    public LichSuDon(IKhoLichSuDon khoLuuTru)
    {
        khoLichSu = khoLuuTru;
    }

    /// <summary>Đọc các lần chuyển trạng thái của đơn đã được kiểm tra quyền.</summary>
    public List<LichSuDon> LayTheoDon(int maDonHang)
    {
        if (maDonHang <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }

        return khoLichSu.LayTheoDon(maDonHang);
    }

    /// <summary>Ghi lịch sử với tài khoản thực hiện; BLL chịu trách nhiệm kiểm tra quyền chuyển trạng thái.</summary>
    public void GhiChuyenTrangThai(int maDonHang, string trangThaiTu, string trangThaiDen,
        int? maNguoiThucHien, string ghiChu)
    {
        string[] cacTrangThai =
        {
            "CHO_XAC_NHAN",
            "DA_XAC_NHAN",
            "DANG_LAM",
            "DANG_GIAO",
            "GIAO_THAT_BAI",
            "HOAN_THANH",
            "DA_HUY",
            "TU_CHOI"
        };
        if (maDonHang <= 0 || !cacTrangThai.Contains(trangThaiTu) || !cacTrangThai.Contains(trangThaiDen)
            || trangThaiTu == trangThaiDen || maNguoiThucHien <= 0 || ghiChu.Length > 255)
        {
            throw new ArgumentException("Thông tin lịch sử chuyển trạng thái không hợp lệ.");
        }

        LichSuDon lichSu = new LichSuDon(khoLichSu)
        {
            MaDonHang = maDonHang,
            TrangThaiTu = trangThaiTu,
            TrangThaiDen = trangThaiDen,
            ThoiDiemChuyen = DateTime.UtcNow,
            MaNguoiThucHien = maNguoiThucHien,
            GhiChu = ghiChu
        };
        khoLichSu.GhiChuyenTrangThai(lichSu);
    }

}
