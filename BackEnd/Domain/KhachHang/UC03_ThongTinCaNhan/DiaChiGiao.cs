namespace LoViSong.Domain;

/// <summary>Địa chỉ theo mục 4.3.4; bổ sung TaoDiaChi theo quyết định được người dùng chấp thuận cho UC-03.</summary>
public sealed class DiaChiGiao
{
    private readonly IKhoDiaChiGiao khoLuuTruDiaChiGiao;

    public int MaDiaChi { get; set; }
    public int MaKhachHang { get; set; }
    public string NguoiNhan { get; set; } = string.Empty;
    public string SoDienThoaiNhan { get; set; } = string.Empty;
    public string DiaChiDayDu { get; set; } = string.Empty;
    public bool LaMacDinh { get; set; }

    /// <summary>Nhận kho dữ liệu mà không thay đổi chữ ký phương thức trong sơ đồ lớp.</summary>
    public DiaChiGiao(IKhoDiaChiGiao khoDiaChi)
    {
        khoLuuTruDiaChiGiao = khoDiaChi;
    }

    /// <summary>Lấy các địa chỉ đã lưu của khách hàng được BLL xác định từ phiên.</summary>
    public List<DiaChiGiao> LayTheoKhach(int maKhachHang)
    {
        return khoLuuTruDiaChiGiao.LayTheoKhach(maKhachHang);
    }

    /// <summary>Tạo địa chỉ cho khách mới; đây là phương thức được bổ sung có chấp thuận.</summary>
    public DiaChiGiao TaoDiaChi(int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu)
    {
        return khoLuuTruDiaChiGiao.TaoDiaChi(maKhachHang, nguoiNhan, soDienThoaiNhan, diaChiDayDu);
    }

    /// <summary>Sửa địa chỉ hiện tại; không sửa thông tin nhận hàng trong đơn cũ.</summary>
    public void CapNhatDiaChi(string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu)
    {
        khoLuuTruDiaChiGiao.CapNhatDiaChi(MaDiaChi, MaKhachHang, nguoiNhan, soDienThoaiNhan, diaChiDayDu);
        NguoiNhan = nguoiNhan;
        SoDienThoaiNhan = soDienThoaiNhan;
        DiaChiDayDu = diaChiDayDu;
    }

    /// <summary>Đặt địa chỉ này làm mặc định và bỏ mặc định của địa chỉ khác cùng khách.</summary>
    public void DatLamMacDinh()
    {
        khoLuuTruDiaChiGiao.DatLamMacDinh(MaDiaChi, MaKhachHang);
        LaMacDinh = true;
    }
}
