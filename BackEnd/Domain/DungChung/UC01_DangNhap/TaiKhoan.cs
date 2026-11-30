namespace LoViSong.Domain;

/// <summary>Lớp tài khoản của nhóm dùng chung, được UC-01 và UC-02 sử dụng lại.</summary>
public sealed class TaiKhoan
{
    private readonly IKhoTaiKhoan khoLuuTruTaiKhoan;
    private readonly IKiemTraMatKhau boKiemTraMatKhau;

    public int MaTaiKhoan { get; set; }
    public string TenDangNhap { get; set; } = string.Empty;
    public string MatKhauBam { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public DateTime ThoiDiemTao { get; set; }

    /// <summary>Nhận thành phần kỹ thuật để giữ đúng chữ ký phương thức trong sơ đồ lớp.</summary>
    public TaiKhoan(IKhoTaiKhoan khoTaiKhoan, IKiemTraMatKhau boKiemTraMatKhau)
    {
        khoLuuTruTaiKhoan = khoTaiKhoan;
        this.boKiemTraMatKhau = boKiemTraMatKhau;
    }

    /// <summary>Tra cứu tài khoản theo tên đăng nhập; trả về null nếu không tồn tại.</summary>
    public TaiKhoan? TimTheoTen(string tenDangNhap)
    {
        return khoLuuTruTaiKhoan.TimTheoTen(tenDangNhap);
    }

    /// <summary>Kiểm tra tên đăng nhập có trùng với tài khoản hiện có.</summary>
    public bool KiemTraTrungTen(string tenDangNhap)
    {
        return khoLuuTruTaiKhoan.KiemTraTrungTen(tenDangNhap);
    }

    /// <summary>Tạo tài khoản với mật khẩu đã băm và vai trò hợp lệ trong giao dịch của BLL.</summary>
    public TaiKhoan TaoTaiKhoan(string tenDangNhap, string matKhauBam, string vaiTro)
    {
        if (vaiTro is not ("KHACH_HANG" or "NHAN_VIEN" or "GIAO_HANG" or "ADMIN"))
        {
            throw new ArgumentException("Vai trò tài khoản không hợp lệ.", nameof(vaiTro));
        }

        return khoLuuTruTaiKhoan.TaoTaiKhoan(tenDangNhap, matKhauBam, vaiTro);
    }

    /// <summary>Đối chiếu mật khẩu nhập với giá trị băm của chính tài khoản này.</summary>
    public bool KiemTraMatKhau(string matKhauNhap)
    {
        return boKiemTraMatKhau.KiemTra(MatKhauBam, matKhauNhap);
    }

    /// <summary>Chỉ tài khoản ACTIVE mới được mở phiên đăng nhập.</summary>
    public bool KiemTraHoatDong()
    {
        return TrangThai == "ACTIVE";
    }

    /// <summary>Lấy vai trò hợp lệ đã lưu để tạo phiên và phân quyền.</summary>
    public string LayVaiTro()
    {
        switch (VaiTro)
        {
            case "KHACH_HANG":
            case "NHAN_VIEN":
            case "GIAO_HANG":
            case "ADMIN":
                return VaiTro;
            default:
                throw new InvalidOperationException("Vai trò tài khoản không hợp lệ.");
        }
    }
}
