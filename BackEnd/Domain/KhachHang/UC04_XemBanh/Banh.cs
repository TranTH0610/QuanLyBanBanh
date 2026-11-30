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
