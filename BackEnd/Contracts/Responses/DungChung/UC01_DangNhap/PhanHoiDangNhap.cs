namespace LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;

/// <summary>Thông tin phiên được phép trả về; không chứa mật khẩu hoặc giá trị băm.</summary>
public sealed class PhanHoiDangNhap
{
    public int MaTaiKhoan { get; init; }
    public string TenDangNhap { get; init; } = string.Empty;
    public string VaiTro { get; init; } = string.Empty;
    public string MaTruyCap { get; init; } = string.Empty;
    public DateTimeOffset HetHanLuc { get; init; }
}
