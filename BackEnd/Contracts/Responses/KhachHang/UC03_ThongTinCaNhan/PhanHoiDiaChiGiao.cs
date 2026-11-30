namespace LoViSong.Contracts.Responses.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Thông tin địa chỉ hiển thị trong hồ sơ cá nhân.</summary>
public sealed class PhanHoiDiaChiGiao
{
    public int MaDiaChi { get; init; }
    public string NguoiNhan { get; init; } = string.Empty;
    public string SoDienThoaiNhan { get; init; } = string.Empty;
    public string DiaChiDayDu { get; init; } = string.Empty;
    public bool LaMacDinh { get; init; }
}
