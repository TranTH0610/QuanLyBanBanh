namespace LoViSong.Domain;

/// <summary>Bốn thuộc tính tồn và phép tính khả dụng theo mục 4.3.8 của tài liệu.</summary>
public sealed class TonBanh
{
    public int MaBanh { get; set; }
    public int SoLuongHienCo { get; set; }
    public int SoLuongDangGiu { get; set; }
    public DateTime ThoiDiemCapNhat { get; set; }

    /// <summary>Tính số có thể bán; database bảo đảm lượng giữ không vượt số hiện có.</summary>
    public int TinhSoKhaDung()
    {
        return SoLuongHienCo - SoLuongDangGiu;
    }
}
