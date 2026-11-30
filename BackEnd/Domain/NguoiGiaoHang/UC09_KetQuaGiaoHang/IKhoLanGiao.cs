namespace LoViSong.Domain;

/// <summary>Kho phân công và kết quả lần giao dùng chung với UC-13.</summary>
public interface IKhoLanGiao
{
    /// <summary>Đọc các lần giao theo đơn, dùng cùng transaction khi đang xử lý.</summary>
    List<LanGiao> LayTheoDon(int maDonHang);

    /// <summary>Thêm lần giao có điều kiện và trả định danh mới.</summary>
    int TaoLanGiao(LanGiao lanGiao);

    /// <summary>Xác định nhân viên giao hàng còn hoạt động từ tài khoản đã xác thực.</summary>
    int TimNguoiGiaoTheoTaiKhoan(int maTaiKhoan);

    /// <summary>Đọc các lần giao được phân công cho người giao.</summary>
    List<LanGiao> LayTheoNguoiGiao(int maNguoiGiaoHang);

    /// <summary>Đọc một lần giao theo định danh.</summary>
    LanGiao? TimLanGiao(int maLanGiao);

    /// <summary>Khóa đơn rồi lần giao đúng chủ, kiểm tra phân công mới nhất trước khi ghi.</summary>
    void KhoaLanGiao(int maLanGiao, int maNguoiGiaoHang);

    /// <summary>Ghi kết quả có điều kiện, chống gửi lặp và xử lý lần giao cũ.</summary>
    bool GhiKetQua(int maLanGiao, int maNguoiGiaoHang, string ketQua, string? lyDo, DateTime thoiDiem);
}
