namespace LoViSong.Domain;

/// <summary>Kho chi tiết đơn dùng chung cho các UC.</summary>
public interface IKhoChiTietDon
{
    /// <summary>Đọc chi tiết đơn hoàn thành theo ngày thu đủ COD, mỗi đơn chỉ một lần.</summary>
    List<ChiTietDon> LayChiTietDaBan(DateTime tuNgay, DateTime denNgay);

    /// <summary>Lưu dòng có snapshot tên/giá và thành tiền do Domain tính.</summary>
    void TaoChiTiet(ChiTietDon chiTiet);
    /// <summary>Đọc chi tiết để hiển thị xác nhận đơn; có thể đọc trong transaction đang mở.</summary>
    List<ChiTietDon> DocKetQua(int maDonHang, bool trongGiaoDich);
}
