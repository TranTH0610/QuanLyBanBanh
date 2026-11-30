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

    /// <summary>UC-15.1: khởi tạo tồn không âm, lượng giữ bằng 0 cùng giao dịch tạo bánh.</summary>
    public TonBanh KhoiTaoTon(int maBanh, int soLuongBanDau)
    {
        if (maBanh <= 0 || soLuongBanDau < 0 || khoTonBanh is null)
        {
            throw new ArgumentException("Mã bánh và tồn ban đầu không hợp lệ hoặc chưa có kho tồn.");
        }
        khoTonBanh.KhoiTaoTon(maBanh, soLuongBanDau);
        return new TonBanh(khoTonBanh)
        {
            MaBanh = maBanh,
            SoLuongHienCo = soLuongBanDau,
            SoLuongDangGiu = 0,
            ThoiDiemCapNhat = DateTime.UtcNow
        };
    }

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

    /// <summary>Điều chỉnh tồn vật lý theo sơ đồ; UC-13 dùng để loại bánh hư sau khi hoàn lượng giữ.</summary>
    public bool DieuChinhTon(int soLuongThayDoi)
    {
        long soLuongMoi = (long)SoLuongHienCo + soLuongThayDoi;
        if (soLuongThayDoi == 0 || soLuongMoi < SoLuongDangGiu || soLuongMoi > int.MaxValue || khoTonBanh is null)
        {
            return false;
        }
        if (!khoTonBanh.DieuChinhTon(MaBanh, soLuongThayDoi))
        {
            return false;
        }

        SoLuongHienCo = (int)soLuongMoi;
        ThoiDiemCapNhat = DateTime.UtcNow;
        return true;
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
