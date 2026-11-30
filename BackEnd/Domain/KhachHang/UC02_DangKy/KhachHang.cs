namespace LoViSong.Domain;

/// <summary>Lớp khách hàng dùng chung UC-02 và UC-03, đúng mục 4.3.2 của tài liệu.</summary>
public sealed class KhachHang
{
    private readonly IKhoKhachHang khoLuuTruKhachHang;

    public int MaKhachHang { get; set; }
    public int MaTaiKhoan { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string TrangThai { get; set; } = string.Empty;

    /// <summary>Nhận kho dùng chung để giữ chữ ký các phương thức đúng sơ đồ lớp.</summary>
    public KhachHang(IKhoKhachHang khoKhachHang)
    {
        khoLuuTruKhachHang = khoKhachHang;
    }

    /// <summary>UC-14: tìm khách theo mã/tên/điện thoại, rỗng là danh sách hiện có.</summary>
    public List<KhachHang> TimKiem(string tuKhoa)
    {
        string tuDaChuanHoa = tuKhoa.Trim();
        if (tuDaChuanHoa.Length > 150)
        {
            throw new ArgumentException("Từ khóa tối đa 150 ký tự.");
        }

        return khoLuuTruKhachHang.TimKiem(tuDaChuanHoa);
    }

    /// <summary>Kiểm tra số điện thoại hoặc email đã nhập có được sử dụng hay chưa.</summary>
    public bool KiemTraTrungLienHe(string? email, string soDienThoai)
    {
        return khoLuuTruKhachHang.KiemTraTrungLienHe(email, soDienThoai);
    }

    /// <summary>Tạo hồ sơ NORMAL gắn với tài khoản mới trong giao dịch của BLL.</summary>
    public KhachHang TaoHoSo(int maTaiKhoan, string hoTen, string soDienThoai, string? email)
    {
        return khoLuuTruKhachHang.TaoHoSo(maTaiKhoan, hoTen, soDienThoai, email);
    }

    /// <summary>Tìm hồ sơ của tài khoản hiện tại theo chữ ký trong sơ đồ lớp.</summary>
    public KhachHang? TimTheoTaiKhoan(int maTaiKhoan)
    {
        return khoLuuTruKhachHang.TimTheoTaiKhoan(maTaiKhoan);
    }

    /// <summary>Lưu liên hệ mới; chỉ cập nhật đối tượng sau khi lệnh ghi thành công.</summary>
    public void CapNhatLienHe(string hoTen, string soDienThoai, string? email)
    {
        khoLuuTruKhachHang.CapNhatLienHe(MaKhachHang, hoTen, soDienThoai, email);
        HoTen = hoTen;
        SoDienThoai = soDienThoai;
        Email = email;
    }
}
