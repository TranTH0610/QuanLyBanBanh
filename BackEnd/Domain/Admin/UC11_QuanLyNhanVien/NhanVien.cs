using System.Text.RegularExpressions;

namespace LoViSong.Domain;

/// <summary>Hồ sơ nhân viên với sáu thuộc tính; thuộc tính và hành vi nằm cùng file.</summary>
public class NhanVien
{
    private readonly IKhoNhanVien khoNhanVien;

    public int MaNhanVien { get; set; }
    public int MaTaiKhoan { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string LoaiNhanVien { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;

    /// <summary>Nhận kho kỹ thuật để giữ chữ ký nghiệp vụ trong sơ đồ lớp.</summary>
    public NhanVien(IKhoNhanVien khoLuuTru)
    {
        khoNhanVien = khoLuuTru;
    }

    /// <summary>Tra cứu theo trạng thái làm việc; chuỗi rỗng lấy tất cả.</summary>
    public List<NhanVien> LayDanhSach(string trangThai)
    {
        if (trangThai is not ("" or "ACTIVE" or "INACTIVE"))
        {
            throw new ArgumentException("Trạng thái nhân viên không hợp lệ.");
        }

        return khoNhanVien.LayDanhSach(trangThai);
    }

    /// <summary>Tạo hồ sơ nhân viên cửa hàng hoặc người giao gắn tài khoản vừa cấp.</summary>
    public NhanVien TaoHoSo(int maTaiKhoan, string hoTen, string loaiNhanVien, string soDienThoai)
    {
        if (maTaiKhoan <= 0)
        {
            throw new ArgumentException("Mã tài khoản không hợp lệ.");
        }

        var thongTin = ChuanHoaHoSo(hoTen, loaiNhanVien, soDienThoai);
        NhanVien nhanVien = new(khoNhanVien)
        {
            MaTaiKhoan = maTaiKhoan,
            HoTen = thongTin.HoTen,
            LoaiNhanVien = loaiNhanVien,
            SoDienThoai = thongTin.SoDienThoai,
            TrangThai = "ACTIVE"
        };
        nhanVien.MaNhanVien = khoNhanVien.TaoHoSo(nhanVien);
        if (nhanVien.MaNhanVien <= 0)
        {
            throw new InvalidOperationException("Không tạo được hồ sơ nhân viên.");
        }

        return nhanVien;
    }

    /// <summary>Tìm hồ sơ theo mã để xem hoặc cập nhật.</summary>
    public NhanVien? TimTheoMa(int maNhanVien)
    {
        if (maNhanVien <= 0)
        {
            throw new ArgumentException("Mã nhân viên không hợp lệ.");
        }

        return khoNhanVien.TimTheoMa(maNhanVien);
    }

    /// <summary>UC-13.4: kiểm tra trạng thái làm việc theo sơ đồ lớp.</summary>
    public bool KiemTraDangHoatDong()
    {
        return TrangThai == "ACTIVE";
    }

    /// <summary>Kiểm tra và sửa tên, loại nhân viên, điện thoại; không đổi tài khoản gắn hồ sơ.</summary>
    public void CapNhatHoSo(string hoTen, string loaiNhanVien, string soDienThoai)
    {
        var thongTin = ChuanHoaHoSo(hoTen, loaiNhanVien, soDienThoai);
        HoTen = thongTin.HoTen;
        LoaiNhanVien = loaiNhanVien;
        SoDienThoai = thongTin.SoDienThoai;
        if (!khoNhanVien.CapNhatHoSo(this))
        {
            throw new InvalidOperationException("Không cập nhật được hồ sơ nhân viên.");
        }
    }

    /// <summary>Dùng chung kiểm tra đầu vào của tạo/sửa, không tạo thêm thao tác nghiệp vụ.</summary>
    private static (string HoTen, string SoDienThoai) ChuanHoaHoSo(string hoTen, string loaiNhanVien, string soDienThoai)
    {
        string tenDaChuanHoa = hoTen.Trim();
        string dienThoaiDaChuanHoa = soDienThoai.Trim();
        if (tenDaChuanHoa.Length is < 1 or > 100
            || loaiNhanVien is not ("CUA_HANG" or "GIAO_HANG")
            || !Regex.IsMatch(dienThoaiDaChuanHoa, @"^[0-9+ ]{9,15}$"))
        {
            throw new ArgumentException("Họ tên, số điện thoại hoặc loại nhân viên không hợp lệ.");
        }

        return (tenDaChuanHoa, dienThoaiDaChuanHoa);
    }
}
