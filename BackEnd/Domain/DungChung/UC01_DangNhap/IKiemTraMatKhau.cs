namespace LoViSong.Domain;

/// <summary>Hợp đồng kiểm tra băm của lớp TaiKhoan trong UC-01.</summary>
public interface IKiemTraMatKhau
{
    /// <summary>Trả về true nếu mật khẩu nhập khớp giá trị băm đã lưu.</summary>
    bool KiemTra(string matKhauBam, string matKhauNhap);
}
