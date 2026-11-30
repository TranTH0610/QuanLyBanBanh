namespace LoViSong.Domain;

/// <summary>Bốn thuộc tính danh mục theo mục 4.3.6, dùng khi hiển thị thông tin bánh.</summary>
public sealed class DanhMucBanh
{
    private readonly IKhoDanhMucBanh khoLuuTruDanhMuc;

    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string TrangThai { get; set; } = string.Empty;

    /// <summary>Nhận kho danh mục để dùng lại cho các UC xem và quản lý bánh.</summary>
    public DanhMucBanh(IKhoDanhMucBanh khoDanhMuc)
    {
        khoLuuTruDanhMuc = khoDanhMuc;
    }

    /// <summary>Tìm danh mục theo mã đúng chữ ký phương thức trong sơ đồ lớp.</summary>
    public DanhMucBanh? TimTheoMa(int maDanhMuc)
    {
        return khoLuuTruDanhMuc.TimTheoMa(maDanhMuc);
    }
}
