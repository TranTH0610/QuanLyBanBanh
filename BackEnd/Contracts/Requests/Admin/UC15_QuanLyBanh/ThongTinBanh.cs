using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;

/// <summary>Thông tin kinh doanh dùng chung cho thêm và sửa bánh.</summary>
public class ThongTinBanh
{
    [Range(1, int.MaxValue)]
    public int MaDanhMuc { get; set; }
    [Required, StringLength(150)]
    public string TenBanh { get; set; } = "";
    public decimal DonGia { get; set; }
    [StringLength(500)]
    public string? MoTa { get; set; }
    [StringLength(300)]
    public string? HinhAnh { get; set; }
    [Required, RegularExpression("^(DANG_BAN|TAM_NGUNG|HET_HANG)$")]
    public string TrangThaiBan { get; set; } = "DANG_BAN";
}
