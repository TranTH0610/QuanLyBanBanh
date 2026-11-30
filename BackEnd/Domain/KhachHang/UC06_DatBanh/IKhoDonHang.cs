namespace LoViSong.Domain;

/// <summary>Đọc/ghi đơn trong cùng transaction, không nhận tổng tiền từ FrontEnd.</summary>
public interface IKhoDonHang
{
    /// <summary>Khóa đúng đơn trong giao dịch trước khi nhân viên xử lý.</summary>
    void KhoaXuLyDon(int maDonHang);

    /// <summary>Đổi trạng thái với điều kiện trạng thái cũ và chưa có phiếu thu.</summary>
    bool ChuyenTrangThai(int maDonHang, string trangThaiTu, string trangThaiDen);

    /// <summary>Kiểm tra mọi phiếu thu trên đơn trước khi giao lại/trả bánh.</summary>
    bool DaCoThuCOD(int maDonHang);

    /// <summary>Đọc đơn theo ngày tạo và trạng thái; rỗng là mọi trạng thái.</summary>
    List<DonHang> LocTheoThoiGian(DateTime tuNgay, DateTime denNgay, string trangThai);

    /// <summary>Đọc đơn theo định danh dùng chung cho giao hàng và xử lý đơn.</summary>
    DonHang? TimTheoMaId(int maDonHang);

    /// <summary>Chỉ ghi kết quả khi đơn vẫn đang giao và kết quả lần giao/phiếu thu phù hợp.</summary>
    bool GhiKetQuaGiao(int maDonHang, string trangThaiDen);

    /// <summary>Đọc các đơn của đúng khách, mới nhất trước.</summary>
    List<DonHang> LayTheoKhach(int maKhachHang);

    /// <summary>Chỉ cập nhật đơn đúng chủ khi vẫn chờ xác nhận; trả false nếu trạng thái đã đổi.</summary>
    bool HuyDon(int maDonHang, int maKhachHang);

    /// <summary>Lưu đơn mới và trả định danh database.</summary>
    int TaoDon(DonHang donHang);
    /// <summary>Lưu tổng đã được Domain tính từ các chi tiết.</summary>
    void LuuTongCOD(int maDonHang, decimal tongCOD);
    /// <summary>Tìm kết quả của đúng chủ sở hữu để xem xác nhận và chống tạo lặp.</summary>
    DonHang? TimKetQua(string maDon, int maKhachHang, bool trongGiaoDich);
    /// <summary>Ghi lịch sử khởi tạo và dọn mục giỏ sau khi đơn đã được lưu đủ.</summary>
    void HoanTatDatDon(DonHang donHang, int maTaiKhoan, int maGioHang);
    /// <summary>Khóa bánh và tồn theo mã trước khi đọc/giữ để xử lý đơn cạnh tranh.</summary>
    void KhoaBanh(int maBanh);
}
