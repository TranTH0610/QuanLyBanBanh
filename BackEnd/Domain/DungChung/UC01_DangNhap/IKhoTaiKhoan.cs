namespace LoViSong.Domain;

/// <summary>Hợp đồng kho tài khoản dùng chung cho các tác nhân và UC xác thực.</summary>
public interface IKhoTaiKhoan
{
    /// <summary>Tìm tài khoản theo tên; trả về null nếu không tồn tại.</summary>
    TaiKhoan? TimTheoTen(string tenDangNhap);

    /// <summary>Kiểm tra tên đã tồn tại theo quy tắc so sánh của database.</summary>
    bool KiemTraTrungTen(string tenDangNhap);

    /// <summary>Lưu tài khoản trong giao dịch đang mở, không nhận mật khẩu thô.</summary>
    TaiKhoan TaoTaiKhoan(string tenDangNhap, string matKhauBam, string vaiTro);
}
