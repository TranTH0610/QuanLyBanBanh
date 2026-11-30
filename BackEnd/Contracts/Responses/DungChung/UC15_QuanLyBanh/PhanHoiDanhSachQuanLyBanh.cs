using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;

namespace LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;

/// <summary>Danh sách kèm danh mục hoạt động để chọn/lọc bằng mã.</summary>
public sealed class PhanHoiDanhSachQuanLyBanh
{
    public List<PhanHoiQuanLyBanh> CacBanh { get; set; } = new();
    public List<PhanHoiDanhMucBanh> CacDanhMuc { get; set; } = new();
}
