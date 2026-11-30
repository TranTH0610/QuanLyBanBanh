namespace LoViSong.Domain;

/// <summary>Bốn thuộc tính tồn và phép tính khả dụng theo mục 4.3.8 của tài liệu.</summary>
public sealed class TonBanh
{
    private readonly IKhoTonBanh? khoTonBanh;

    /// <summary>Nhận kho khi cần giữ tồn; đối tượng chỉ tính khả dụng có thể không cần kho.</summary>
    public TonBanh(IKhoTonBanh? khoLuuTruTon = null)
    {
        khoTonBanh = khoLuuTruTon;
    }

    public int MaBanh { get; set; }
    public int SoLuongHienCo { get; set; }
    public int SoLuongDangGiu { get; set; }
    public DateTime ThoiDiemCapNhat { get; set; }

    /// <summary>Tính số có thể bán; database bảo đảm lượng giữ không vượt số hiện có.</summary>
    public int TinhSoKhaDung()
    {
        return SoLuongHienCo - SoLuongDangGiu;
    }

    /// <summary>Chốt bán lượng đã giữ; chỉ đổi đối tượng sau khi database cập nhật thành công.</summary>
    public void ChotSoLuongBan(int soLuong)
    {
        if (soLuong <= 0)
        {
            throw new ArgumentException("Số lượng chốt bán phải lớn hơn 0.");
        }

        if (khoTonBanh is null || soLuong > SoLuongDangGiu || soLuong > SoLuongHienCo)
        {
            throw new InvalidOperationException("Không đủ lượng đang giữ để chốt bán.");
        }

        khoTonBanh.ChotSoLuongBan(MaBanh, soLuong);
        SoLuongHienCo -= soLuong;
        SoLuongDangGiu -= soLuong;
        ThoiDiemCapNhat = DateTime.UtcNow;
    }

    /// <summary>Giải phóng lượng đã giữ khi hủy/từ chối; không tăng tồn vật lý.</summary>
    public void HoanSoLuong(int soLuong)
    {
        if (soLuong <= 0)
        {
            throw new ArgumentException("Số lượng hoàn phải lớn hơn 0.");
        }

        if (khoTonBanh is null || soLuong > SoLuongDangGiu)
        {
            throw new InvalidOperationException("Không đủ lượng đang giữ để hoàn. Đơn chưa được hủy.");
        }

        khoTonBanh.HoanSoLuong(MaBanh, soLuong);
        SoLuongDangGiu -= soLuong;
        ThoiDiemCapNhat = DateTime.UtcNow;
    }

    /// <summary>Giữ lượng dương nếu còn đủ; chỉ cập nhật đối tượng khi database giữ thành công.</summary>
    public bool GiuSoLuong(int soLuong)
    {
        if (soLuong <= 0)
        {
            throw new ArgumentException("Số lượng giữ phải lớn hơn 0.");
        }

        if (soLuong > TinhSoKhaDung())
        {
            return false;
        }

        if (khoTonBanh is null)
        {
            throw new InvalidOperationException("Chưa có kho để giữ số lượng bánh.");
        }

        if (!khoTonBanh.GiuSoLuong(MaBanh, soLuong))
        {
            return false;
        }

        SoLuongDangGiu += soLuong;
        ThoiDiemCapNhat = DateTime.UtcNow;
        return true;
    }
}
