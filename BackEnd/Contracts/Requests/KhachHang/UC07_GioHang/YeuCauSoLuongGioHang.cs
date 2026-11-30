using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC07_GioHang;

/// <summary>Số lượng mong muốn; không nhận chủ sở hữu hoặc đơn giá từ trình duyệt.</summary>
public class YeuCauSoLuongGioHang
{
    [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải là số nguyên dương.")]
    public int SoLuong { get; set; }
}
