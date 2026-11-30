using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;

namespace LoViSong.Contracts.Responses.NguoiGiaoHang.UC09_KetQuaGiaoHang;

/// <summary>Phân công thuộc chủ phiên và snapshot đơn, không trả dữ liệu tài khoản người khác.</summary>
public sealed class PhanHoiLanGiao
{
    public int MaLanGiao { get; set; }
    public int LanThu { get; set; }
    public string KetQuaLanGiao { get; set; } = string.Empty;
    public string? LyDoThatBai { get; set; }
    public DateTime ThoiDiemBanGiao { get; set; }
    public DateTime? ThoiDiemKetQua { get; set; }
    public decimal? SoTienDaThu { get; set; }
    public bool ChoPhepCapNhat { get; set; }
    public PhanHoiDonDaDat DonHang { get; set; } = new();
}
