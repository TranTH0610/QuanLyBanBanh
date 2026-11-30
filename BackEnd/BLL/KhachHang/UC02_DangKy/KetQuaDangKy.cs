namespace LoViSong.BLL.KhachHang.UC02_DangKy;

/// <summary>Kết quả UC-02, chỉ chứa thông tin tối thiểu phục vụ phản hồi.</summary>
public sealed record KetQuaDangKy(
    TrangThaiDangKy TrangThai,
    int MaTaiKhoan = 0,
    int MaKhachHang = 0,
    string TenDangNhap = "");

/// <summary>Các tình huống nghiệp vụ của đăng ký khách hàng.</summary>
public enum TrangThaiDangKy
{
    ThanhCong,
    TrungTen,
    TrungLienHe
}
