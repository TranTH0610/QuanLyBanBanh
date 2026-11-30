using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC07_GioHang;

/// <summary>Dùng lại kiểm tra số lượng khi thêm bánh thật.</summary>
public sealed class YeuCauThemBanhVaoGio : YeuCauSoLuongGioHang
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã bánh không hợp lệ.")]
    public int MaBanh { get; set; }
}
