namespace LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;

/// <summary>Danh sách bánh và danh mục dùng để dựng trang chủ, menu.</summary>
public sealed class PhanHoiDanhSachBanh
{
    public List<PhanHoiBanh> CacBanh { get; set; } = [];
    public List<PhanHoiDanhMucBanh> CacDanhMuc { get; set; } = [];
}
