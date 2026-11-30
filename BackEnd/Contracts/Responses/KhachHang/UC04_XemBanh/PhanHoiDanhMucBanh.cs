namespace LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;

/// <summary>Mã và tên danh mục hoạt động, lấy từ database thay cho danh mục mẫu.</summary>
public sealed class PhanHoiDanhMucBanh
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
}
