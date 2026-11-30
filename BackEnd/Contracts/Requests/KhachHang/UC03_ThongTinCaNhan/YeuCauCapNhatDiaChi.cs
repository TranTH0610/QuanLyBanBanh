using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Địa chỉ đã lưu được chọn để cập nhật cùng liên hệ trong UC-03.2.</summary>
public sealed class YeuCauCapNhatDiaChi : YeuCauLuuDiaChi
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã địa chỉ phải là số nguyên dương.")]
    public int MaDiaChi { get; set; }
}
