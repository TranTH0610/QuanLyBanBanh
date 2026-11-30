namespace LoViSong.Domain;

/// <summary>Ba thuộc tính và bốn phương thức giỏ hàng theo mục 4.3.10 của tài liệu.</summary>
public sealed class GioHang
{
    private readonly IKhoGioHang khoLuuTruGioHang;
    private readonly MucGioHang lopMucGioHang;
    private List<MucGioHang>? cacMucDaDoc;

    public int MaGioHang { get; set; }
    public int MaKhachHang { get; set; }
    public DateTime ThoiDiemCapNhat { get; set; }

    /// <summary>Nhận kho dùng chung, không tách thuộc tính và phương thức của lớp.</summary>
    public GioHang(IKhoGioHang khoGioHang, MucGioHang mucGioHang)
    {
        khoLuuTruGioHang = khoGioHang;
        lopMucGioHang = mucGioHang;
    }

    /// <summary>Tìm giỏ đã có của khách; việc xem không tự tạo dòng giỏ mới.</summary>
    public GioHang? TimTheoKhach(int maKhachHang)
    {
        return khoLuuTruGioHang.TimTheoKhach(maKhachHang);
    }

    /// <summary>Tính tổng tiền các mục theo đơn giá tạm tính đang lưu.</summary>
    public decimal TinhTongTienTamTinh()
    {
        decimal tongTien = 0;
        foreach (MucGioHang muc in LayCacMuc())
        {
            tongTien += muc.TinhTienDong();
        }

        return tongTien;
    }

    /// <summary>Tìm mục đã có, cộng số lượng qua hành vi của mục rồi lưu trong giao dịch của BLL.</summary>
    public void ThemBanh(int maBanh, int soLuong, decimal donGia)
    {
        if (MaKhachHang <= 0)
        {
            throw new InvalidOperationException("Cần xác định khách sở hữu giỏ trước khi thêm bánh.");
        }

        MucGioHang? mucDaCo = lopMucGioHang.TimMuc(MaGioHang, maBanh);
        MucGioHang muc = lopMucGioHang.TaoMucChuaLuu(MaGioHang, maBanh);
        if (mucDaCo is not null)
        {
            muc.SoLuong = mucDaCo.SoLuong;
        }

        muc.ThemSoLuong(soLuong, donGia);

        // Domain quyết định số lượng cuối; DAL chỉ lưu và bảo vệ điều kiện ghi đồng thời.
        MaGioHang = khoLuuTruGioHang.LuuMuc(MaKhachHang, muc);
        cacMucDaDoc = null;
        ThoiDiemCapNhat = DateTime.UtcNow;
    }

    /// <summary>Xóa mục trong giỏ hiện tại, không xóa bánh hoặc thay số lượng tồn.</summary>
    public void XoaBanh(int maBanh)
    {
        LayCacMuc();
        MucGioHang? muc = null;
        foreach (MucGioHang dong in cacMucDaDoc!)
        {
            if (dong.MaBanh == maBanh)
            {
                muc = dong;
                break;
            }
        }
        if (muc is null)
        {
            throw new KeyNotFoundException("Bánh không có trong giỏ của bạn.");
        }

        khoLuuTruGioHang.XoaBanh(MaGioHang, maBanh);
        cacMucDaDoc!.Remove(muc);
        ThoiDiemCapNhat = DateTime.UtcNow;
    }

    /// <summary>Đọc quan hệ mục giỏ một lần để danh sách hiển thị và tổng tiền dùng cùng dữ liệu.</summary>
    private IReadOnlyList<MucGioHang> LayCacMuc()
    {
        if (cacMucDaDoc is null)
        {
            cacMucDaDoc = lopMucGioHang.LayTheoGio(MaGioHang);
        }

        return cacMucDaDoc.AsReadOnly();
    }

    /// <summary>Nhận các mục BLL đã đọc theo sequence để tính tổng trên cùng dữ liệu, không đọc lại khi đang ghi.</summary>
    internal void NhanCacMuc(List<MucGioHang> cacMuc)
    {
        foreach (MucGioHang muc in cacMuc)
        {
            if (muc.MaGioHang != MaGioHang)
            {
                throw new InvalidOperationException("Mục không thuộc giỏ đang xử lý.");
            }
        }

        cacMucDaDoc = new List<MucGioHang>(cacMuc);
    }
}
