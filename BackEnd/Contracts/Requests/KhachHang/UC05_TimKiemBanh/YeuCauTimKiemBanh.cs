using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.KhachHang.UC05_TimKiemBanh;

/// <summary>Bộ lọc công khai; bỏ mã danh mục nghĩa là xem mọi danh mục đang hoạt động.</summary>
public sealed class YeuCauTimKiemBanh
{
    [StringLength(150, ErrorMessage = "Từ khóa tối đa 150 ký tự.")]
    public string? TuKhoa { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Mã danh mục phải là số nguyên dương.")]
    public int? MaDanhMuc { get; set; }
}
