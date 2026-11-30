namespace LoViSong.Domain;

/// <summary>Thông tin và phương thức xem bánh theo mục 4.3.7 của tài liệu.</summary>
public sealed class Banh
{
    private readonly IKhoBanh khoLuuTruBanh;

    public int MaBanh { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenBanh { get; set; } = string.Empty;
    public decimal DonGiaHienHanh { get; set; }
    public string? MoTa { get; set; }
    public string? DuongDanHinhAnh { get; set; }
    public string TrangThaiBan { get; set; } = string.Empty;

    /// <summary>Nhận kho dùng chung; giữ nguyên thuộc tính và phương thức trong cùng lớp.</summary>
    public Banh(IKhoBanh khoBanh)
    {
        khoLuuTruBanh = khoBanh;
    }

    /// <summary>UC-15.1: kiểm tra tên chuẩn hóa trên mọi trạng thái kinh doanh.</summary>
    public bool KiemTraTrungTen(string tenBanh)
    {
        return khoLuuTruBanh.KiemTraTrungTen(ChuanHoaTenBanh(tenBanh));
    }

    /// <summary>UC-15.1: tạo bánh đang bán; BLL kiểm tra danh mục và khởi tạo tồn cùng giao dịch.</summary>
    public Banh TaoBanh(int maDanhMuc, string tenBanh, decimal donGia, string? moTa, string? hinhAnh)
    {
        KiemTraThongTin(maDanhMuc, tenBanh, donGia, moTa, hinhAnh);
        Banh banh = new(khoLuuTruBanh)
        {
            MaDanhMuc = maDanhMuc,
            TenBanh = ChuanHoaTenBanh(tenBanh),
            DonGiaHienHanh = donGia,
            MoTa = moTa?.Trim(),
            DuongDanHinhAnh = hinhAnh?.Trim(),
            TrangThaiBan = "DANG_BAN"
        };
        banh.MaBanh = khoLuuTruBanh.TaoBanh(banh);
        return banh;
    }

    /// <summary>UC-15.2: kiểm tra và lưu thông tin kinh doanh; giữ nguyên snapshot đơn hàng.</summary>
    public void CapNhatThongTin(int maDanhMuc, string tenBanh, decimal donGia, string? moTa, string? hinhAnh)
    {
        KiemTraThongTin(maDanhMuc, tenBanh, donGia, moTa, hinhAnh);
        Banh thongTinMoi = new(khoLuuTruBanh)
        {
            MaBanh = MaBanh,
            MaDanhMuc = maDanhMuc,
            TenBanh = ChuanHoaTenBanh(tenBanh),
            DonGiaHienHanh = donGia,
            MoTa = moTa?.Trim(),
            DuongDanHinhAnh = hinhAnh?.Trim()
        };
        khoLuuTruBanh.CapNhatThongTin(thongTinMoi);
        MaDanhMuc = thongTinMoi.MaDanhMuc;
        TenBanh = thongTinMoi.TenBanh;
        DonGiaHienHanh = thongTinMoi.DonGiaHienHanh;
        MoTa = thongTinMoi.MoTa;
        DuongDanHinhAnh = thongTinMoi.DuongDanHinhAnh;
    }

    /// <summary>UC-15.2: tạm ngừng bán theo đúng phương thức trong sequence.</summary>
    public void NgungBan()
    {
        DoiTrangThaiBan("TAM_NGUNG");
    }

    /// <summary>Phương thức bổ sung đã được duyệt cho UC-15: mở lại hoặc đổi trạng thái bán.</summary>
    public void DoiTrangThaiBan(string trangThaiMoi)
    {
        if (MaBanh <= 0 || trangThaiMoi is not ("DANG_BAN" or "HET_HANG" or "TAM_NGUNG"))
        {
            throw new ArgumentException("Trạng thái kinh doanh không hợp lệ.");
        }
        khoLuuTruBanh.DoiTrangThaiBan(MaBanh, trangThaiMoi);
        TrangThaiBan = trangThaiMoi;
    }

    /// <summary>Kiểm tra dữ liệu theo đúng giới hạn schema trước khi ghi.</summary>
    private static void KiemTraThongTin(int maDanhMuc, string tenBanh, decimal donGia, string? moTa, string? hinhAnh)
    {
        KiemTraMaDanhMuc(maDanhMuc);
        ChuanHoaTenBanh(tenBanh);
        if (donGia <= 0 || donGia > 999999999999.99m || decimal.Round(donGia, 2) != donGia)
        {
            throw new ArgumentException("Giá phải dương, tối đa 999999999999,99 và có tối đa hai chữ số thập phân.");
        }
        if (moTa?.Length > 500 || hinhAnh?.Length > 300)
        {
            throw new ArgumentException("Mô tả tối đa 500 ký tự; đường dẫn ảnh tối đa 300 ký tự.");
        }
        // Chỉ lưu đường dẫn Web hoặc HTTP(S), không chấp nhận mã thực thi trong URL.
        if (!string.IsNullOrWhiteSpace(hinhAnh) && !hinhAnh.StartsWith("/Web/Assets/images/", StringComparison.Ordinal)
            && !(Uri.TryCreate(hinhAnh, UriKind.Absolute, out var diaChi) && diaChi.Scheme is "http" or "https"))
        {
            throw new ArgumentException("Ảnh phải là đường dẫn /Web/Assets/images/ hoặc URL HTTP(S).");
        }
    }

    /// <summary>Tên có nội dung, không vượt 150 ký tự của BANH.ten_banh.</summary>
    private static string ChuanHoaTenBanh(string tenBanh)
    {
        string ten = (tenBanh ?? "").Trim();
        if (ten.Length == 0 || ten.Length > 150)
        {
            throw new ArgumentException("Tên bánh bắt buộc, tối đa 150 ký tự.");
        }
        return ten;
    }

    /// <summary>Lấy bánh đang được giới thiệu, bao gồm bánh hết hàng và không gồm bánh tạm ngừng.</summary>
    public List<Banh> LayDangBan()
    {
        return khoLuuTruBanh.LayDangBan();
    }

    /// <summary>Tìm bánh theo mã; BLL quyết định có công khai bánh này cho khách hay không.</summary>
    public Banh? TimTheoMa(int maBanh)
    {
        return khoLuuTruBanh.TimTheoMa(maBanh);
    }

    /// <summary>UC-05.1: tìm theo một phần tên; từ khóa trống trả danh sách mặc định.</summary>
    public List<Banh> TimTheoTen(string tuKhoa)
    {
        string tuKhoaDaChuanHoa = ChuanHoaTuKhoa(tuKhoa);
        if (tuKhoaDaChuanHoa.Length == 0)
        {
            return LayDangBan();
        }

        return khoLuuTruBanh.TimKiem(tuKhoaDaChuanHoa, null);
    }

    /// <summary>UC-05.2: chỉ lọc bằng mã danh mục dương; danh mục không khả dụng trả danh sách trống.</summary>
    public List<Banh> LocTheoDanhMuc(int maDanhMuc)
    {
        KiemTraMaDanhMuc(maDanhMuc);
        return khoLuuTruBanh.TimKiem(string.Empty, maDanhMuc);
    }

    /// <summary>Bỏ khoảng trắng hai đầu và giới hạn độ dài theo tên bánh trong schema.</summary>
    private static string ChuanHoaTuKhoa(string tuKhoa)
    {
        string ketQua = (tuKhoa ?? string.Empty).Trim();
        if (ketQua.Length > 150)
        {
            throw new ArgumentException("Từ khóa tối đa 150 ký tự.");
        }

        return ketQua;
    }

    /// <summary>Chặn mã danh mục sai ngay trong Domain, kể cả khi được gọi ngoài API.</summary>
    private static void KiemTraMaDanhMuc(int maDanhMuc)
    {
        if (maDanhMuc <= 0)
        {
            throw new ArgumentException("Mã danh mục phải là số nguyên dương.");
        }
    }
}
