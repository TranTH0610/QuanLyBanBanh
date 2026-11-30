namespace LoViSong.Domain;

/// <summary>Hợp đồng kho hồ sơ của nhóm khách hàng, được các UC sử dụng lại.</summary>
public interface IKhoKhachHang
{
    /// <summary>Tìm theo mã, tên hoặc điện thoại, gồm cả hồ sơ bị khóa.</summary>
    List<KhachHang> TimKiem(string tuKhoa);

    /// <summary>Kiểm tra điện thoại hoặc email đã nhập có trùng khách hiện có.</summary>
    bool KiemTraTrungLienHe(string? email, string soDienThoai);

    /// <summary>Lưu hồ sơ khách hàng trong giao dịch đang mở của nghiệp vụ.</summary>
    KhachHang TaoHoSo(int maTaiKhoan, string hoTen, string soDienThoai, string? email);

    /// <summary>Tìm hồ sơ theo tài khoản khách hàng đang hoạt động.</summary>
    KhachHang? TimTheoTaiKhoan(int maTaiKhoan);

    /// <summary>Cập nhật liên hệ của hồ sơ đang hoạt động trong giao dịch hiện tại.</summary>
    void CapNhatLienHe(int maKhachHang, string hoTen, string soDienThoai, string? email);
}
