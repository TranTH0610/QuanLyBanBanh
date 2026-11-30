namespace LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;

/// <summary>Chỉ chiếu lịch sử của khoản COD đang xem, không trả nội dung nhật ký quản trị khác.</summary>
public sealed class PhanHoiLichSuDoiSoat
{
    public DateTime ThoiDiem { get; set; }
    public string NguoiKiemTra { get; set; } = string.Empty;
    public string KetQua { get; set; } = string.Empty;
    public string? HuongXuLy { get; set; }
}
