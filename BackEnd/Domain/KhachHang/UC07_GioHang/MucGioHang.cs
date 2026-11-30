namespace LoViSong.Domain;

/// <summary>Bốn thuộc tính và hành vi mục giỏ theo mục 4.3.11 của tài liệu.</summary>
public sealed class MucGioHang
{
    private readonly IKhoMucGioHang khoLuuTruMucGio;
    private readonly Banh lopBanh;
    private readonly IKhoDanhMucBanh khoDanhMuc;
    private readonly IKhoTonBanh khoTonBanh;
    private GioHang? gioHangChuaMuc;

    public int MaGioHang { get; set; }
    public int MaBanh { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGiaTamTinh { get; set; }

    /// <summary>Nhận kho mục giỏ và các lớp/kho dùng chung để kiểm tra bánh trước khi thay số lượng.</summary>
    public MucGioHang(IKhoMucGioHang khoMucGio, Banh banh,
        IKhoDanhMucBanh khoDanhMucBanh, IKhoTonBanh khoLuuTruTon)
    {
        khoLuuTruMucGio = khoMucGio;
        lopBanh = banh;
        khoDanhMuc = khoDanhMucBanh;
        khoTonBanh = khoLuuTruTon;
    }

    /// <summary>Đọc các mục trong giỏ được BLL xác định theo chủ phiên.</summary>
    public List<MucGioHang> LayTheoGio(int maGioHang)
    {
        return khoLuuTruMucGio.LayTheoGio(maGioHang);
    }

    /// <summary>Tìm mục theo đúng khóa ghép giỏ và bánh.</summary>
    public MucGioHang? TimMuc(int maGioHang, int maBanh)
    {
        return khoLuuTruMucGio.TimMuc(maGioHang, maBanh);
    }

    /// <summary>Tự kiểm tra số lượng, trạng thái và tồn trước khi lưu; lỗi giữ nguyên thuộc tính cũ.</summary>
    public void CapNhatSoLuong(int soLuongMoi)
    {
        KiemTraSoLuongKhaDung(soLuongMoi);
        khoLuuTruMucGio.CapNhatSoLuong(MaGioHang, MaBanh, soLuongMoi);
        SoLuong = soLuongMoi;
        if (gioHangChuaMuc is not null)
        {
            // UC-07.3: chính mục giỏ yêu cầu giỏ tính lại tổng sau cập nhật.
            gioHangChuaMuc.TinhTongTienTamTinh();
        }
    }

    /// <summary>Tính tiền dòng bằng số lượng nhân đơn giá tạm tính.</summary>
    public decimal TinhTienDong()
    {
        return SoLuong * DonGiaTamTinh;
    }

    /// <summary>Gắn quan hệ mục–giỏ từ dữ liệu BLL đã đọc trước khi ghi, tránh truy vấn bị chặn bởi giao dịch hiện tại.</summary>
    internal void GanGioHang(GioHang gioHang, List<MucGioHang> cacMuc)
    {
        if (gioHang.MaGioHang != MaGioHang)
        {
            throw new InvalidOperationException("Mục không thuộc giỏ đang xử lý.");
        }

        List<MucGioHang> cacMucDongBo = new List<MucGioHang>();
        foreach (MucGioHang muc in cacMuc)
        {
            if (muc.MaBanh == MaBanh)
            {
                cacMucDongBo.Add(this);
            }
            else
            {
                cacMucDongBo.Add(muc);
            }
        }

        gioHang.NhanCacMuc(cacMucDongBo);
        gioHangChuaMuc = gioHang;
    }

    /// <summary>Tạo mục chưa ghi để GioHang xử lý lần thêm đầu mà không thêm phương thức công khai ngoài sơ đồ.</summary>
    internal MucGioHang TaoMucChuaLuu(int maGioHang, int maBanh)
    {
        return new MucGioHang(khoLuuTruMucGio, lopBanh, khoDanhMuc, khoTonBanh)
        {
            MaGioHang = maGioHang,
            MaBanh = maBanh
        };
    }

    /// <summary>Cộng số lượng an toàn và kiểm tra tổng trước khi thay đổi mục; chưa ghi database.</summary>
    internal void ThemSoLuong(int soLuongThem, decimal donGia)
    {
        if (soLuongThem <= 0 || donGia <= 0)
        {
            throw new ArgumentException("Số lượng và đơn giá phải lớn hơn 0.");
        }

        long soLuongSauKhiThem = (long)SoLuong + soLuongThem;
        if (soLuongSauKhiThem > int.MaxValue)
        {
            throw new InvalidOperationException("Tổng số lượng vượt giới hạn cho phép.");
        }

        KiemTraSoLuongKhaDung((int)soLuongSauKhiThem);
        SoLuong = (int)soLuongSauKhiThem;
        DonGiaTamTinh = donGia;
    }

    /// <summary>Dùng chung quy tắc cho thêm và sửa; tồn thiếu hoặc bánh/danh mục ngừng đều bị từ chối.</summary>
    private void KiemTraSoLuongKhaDung(int soLuongMoi)
    {
        if (soLuongMoi <= 0)
        {
            throw new ArgumentException("Số lượng phải là số nguyên dương.");
        }

        Banh? banh = lopBanh.TimTheoMa(MaBanh);
        if (banh is null || banh.TrangThaiBan != "DANG_BAN")
        {
            throw new InvalidOperationException("Bánh hiện không còn khả dụng.");
        }

        DanhMucBanh? danhMuc = khoDanhMuc.TimTheoMa(banh.MaDanhMuc);
        Dictionary<int, TonBanh> cacTonBanh = khoTonBanh.LayTheoCacBanh(new List<int> { MaBanh });
        cacTonBanh.TryGetValue(MaBanh, out TonBanh? tonBanh);
        if (danhMuc is null || danhMuc.TrangThai != "ACTIVE" || tonBanh is null
            || soLuongMoi > tonBanh.TinhSoKhaDung())
        {
            throw new InvalidOperationException("Số lượng bánh khả dụng không đủ hoặc bánh đã ngừng bán.");
        }
    }
}
