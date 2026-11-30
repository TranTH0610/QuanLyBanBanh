using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Dữ liệu thêm hoặc sửa địa chỉ; chủ sở hữu luôn do BackEnd xác định từ phiên.</summary>
public class YeuCauLuuDiaChi
{
    [Required(ErrorMessage = "Vui lòng nhập người nhận.")]
    [StringLength(100, ErrorMessage = "Người nhận tối đa 100 ký tự.")]
    public string NguoiNhan { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại người nhận.")]
    [RegularExpression(@"\+?[0-9]{9,14}", ErrorMessage = "Điện thoại gồm 9–14 chữ số, có thể bắt đầu bằng +.")]
    public string SoDienThoaiNhan { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
    [StringLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    public string DiaChiDayDu { get; init; } = string.Empty;

    public bool DatLamMacDinh { get; init; }
}
