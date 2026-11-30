namespace LoViSong.Domain;

/// <summary>Hợp đồng đọc và cập nhật địa chỉ dùng bởi lớp DiaChiGiao.</summary>
public interface IKhoDiaChiGiao
{
    /// <summary>Lấy toàn bộ địa chỉ đã lưu của một khách hàng.</summary>
    List<DiaChiGiao> LayTheoKhach(int maKhachHang);

    /// <summary>Tạo địa chỉ mới cho khách trong giao dịch đang mở.</summary>
    DiaChiGiao TaoDiaChi(int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu);

    /// <summary>Sửa đúng địa chỉ thuộc khách hàng trong giao dịch hiện tại.</summary>
    void CapNhatDiaChi(int maDiaChi, int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu);

    /// <summary>Đặt duy nhất một địa chỉ mặc định trong phạm vi cùng khách hàng.</summary>
    void DatLamMacDinh(int maDiaChi, int maKhachHang);
}
