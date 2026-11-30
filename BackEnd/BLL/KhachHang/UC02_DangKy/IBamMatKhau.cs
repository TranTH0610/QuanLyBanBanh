namespace LoViSong.BLL.KhachHang.UC02_DangKy;

/// <summary>Tạo giá trị băm cùng định dạng với bộ xác thực UC-01.</summary>
public interface IBamMatKhau
{
    /// <summary>Băm mật khẩu với salt ngẫu nhiên; không thay đổi khoảng trắng người dùng nhập.</summary>
    string Bam(string matKhau);
}
