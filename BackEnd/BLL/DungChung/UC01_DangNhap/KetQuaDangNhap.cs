using LoViSong.Domain;

namespace LoViSong.BLL.DungChung.UC01_DangNhap;

/// <summary>Kết quả xác thực nội bộ; không trả trực tiếp đối tượng này ra API.</summary>
public sealed record KetQuaDangNhap(TrangThaiDangNhap TrangThai, TaiKhoan? TaiKhoan = null);

/// <summary>Các kết quả nghiệp vụ của UC-01.</summary>
public enum TrangThaiDangNhap
{
    ThanhCong,
    SaiThongTin,
    KhongHoatDong
}
