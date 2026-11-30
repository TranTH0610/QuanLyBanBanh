namespace LoViSong.Domain;

/// <summary>Tám thuộc tính và các phương thức UC-09 theo mục 4.3.15, giữ trong cùng file.</summary>
public class LanGiao
{
    private readonly IKhoLanGiao khoLanGiao;

    public int MaLanGiao { get; set; }
    public int MaDonHang { get; set; }
    public int MaNguoiGiaoHang { get; set; }
    public int LanThu { get; set; }
    public string KetQuaLanGiao { get; set; } = string.Empty;
    public string? LyDoThatBai { get; set; }
    public DateTime ThoiDiemBanGiao { get; set; }
    public DateTime? ThoiDiemKetQua { get; set; }

    /// <summary>Nhận kho kỹ thuật dùng chung cho các UC làm việc với lần giao.</summary>
    public LanGiao(IKhoLanGiao khoLuuTru)
    {
        khoLanGiao = khoLuuTru;
    }

    /// <summary>Đọc phân công của người giao đã được xác định từ tài khoản.</summary>
    public List<LanGiao> LayTheoNguoiGiao(int maNguoiGiaoHang)
    {
        if (maNguoiGiaoHang <= 0)
        {
            throw new ArgumentException("Mã người giao hàng không hợp lệ.");
        }

        return khoLanGiao.LayTheoNguoiGiao(maNguoiGiaoHang);
    }

    /// <summary>Tìm lần giao; BLL kiểm tra quyền trước khi trả thông tin hoặc cập nhật.</summary>
    public LanGiao? TimLanGiao(int maLanGiao)
    {
        if (maLanGiao <= 0)
        {
            throw new ArgumentException("Mã lần giao không hợp lệ.");
        }

        return khoLanGiao.TimLanGiao(maLanGiao);
    }

    /// <summary>Chỉ kết thúc lần đang giao, không ghi đè kết quả cũ.</summary>
    public void GhiNhanGiaoThanhCong(DateTime thoiDiem)
    {
        if (KetQuaLanGiao != "DANG_GIAO" || ThoiDiemKetQua is not null || thoiDiem < ThoiDiemBanGiao
            || !khoLanGiao.GhiKetQua(MaLanGiao, MaNguoiGiaoHang, "THANH_CONG", null, thoiDiem))
        {
            throw new InvalidOperationException("Lần giao không còn được phép xác nhận thành công.");
        }

        KetQuaLanGiao = "THANH_CONG";
        LyDoThatBai = null;
        ThoiDiemKetQua = thoiDiem;
    }

    /// <summary>Ghi kết quả thất bại và lý do, không thay đổi tồn hoặc tạo phiếu thu.</summary>
    public void GhiNhanGiaoThatBai(string lyDo, DateTime thoiDiem)
    {
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Length > 255)
        {
            throw new ArgumentException("Lý do giao thất bại phải có từ 1 đến 255 ký tự.");
        }

        if (KetQuaLanGiao != "DANG_GIAO" || ThoiDiemKetQua is not null || thoiDiem < ThoiDiemBanGiao
            || !khoLanGiao.GhiKetQua(MaLanGiao, MaNguoiGiaoHang, "THAT_BAI", lyDo.Trim(), thoiDiem))
        {
            throw new InvalidOperationException("Lần giao không còn được phép báo thất bại.");
        }

        KetQuaLanGiao = "THAT_BAI";
        LyDoThatBai = lyDo.Trim();
        ThoiDiemKetQua = thoiDiem;
    }
}
