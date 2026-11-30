namespace LoViSong.Domain;

/// <summary>Hợp đồng truy cập giỏ, dùng giao dịch khi ghi và khóa theo chủ sở hữu.</summary>
public interface IKhoGioHang
{
    /// <summary>Tìm giỏ đã tồn tại, không tạo khi đọc.</summary>
    GioHang? TimTheoKhach(int maKhachHang);

    /// <summary>Khóa hồ sơ hợp lệ để các thay đổi giỏ của cùng khách được thực hiện lần lượt.</summary>
    void KhoaTheoKhach(int maKhachHang);

    /// <summary>Lưu số lượng cuối do Domain quyết định, tạo giỏ nếu cần và trả mã giỏ thực tế.</summary>
    int LuuMuc(int maKhachHang, MucGioHang muc);

    /// <summary>Xóa đúng mục của giỏ đang thao tác.</summary>
    void XoaBanh(int maGioHang, int maBanh);

}
