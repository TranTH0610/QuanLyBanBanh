namespace LoViSong.Contracts.Responses.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Hồ sơ và địa chỉ của khách đang đăng nhập; không trả thông tin xác thực.</summary>
public sealed class PhanHoiThongTinCaNhan
{
    public int MaKhachHang { get; init; }
    public string HoTen { get; init; } = string.Empty;
    public string SoDienThoai { get; init; } = string.Empty;
    public string? Email { get; init; }
    public List<PhanHoiDiaChiGiao> CacDiaChi { get; init; } = [];
}

