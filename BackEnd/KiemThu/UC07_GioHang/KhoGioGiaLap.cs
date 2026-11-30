using LoViSong.Domain;

namespace LoViSong.KiemThu.UC07_GioHang;

/// <summary>Kho thử chỉ chép dữ liệu; cố ý không kiểm tra tồn/cộng số lượng để kiểm chứng hành vi Domain.</summary>
internal sealed class KhoGioGiaLap : IKhoGioHang, IKhoMucGioHang, IKhoBanh, IKhoDanhMucBanh, IKhoTonBanh
{
    /// <summary>Kho giỏ không tham gia UC-15; chặn gọi nhầm thao tác quản lý.</summary>
    public void KhoiTaoTon(int maBanh, int soLuongBanDau)
    {
        throw new NotSupportedException("Giỏ hàng không khởi tạo tồn.");
    }

    /// <summary>Kho giỏ không đọc danh sách quản trị.</summary>
    public List<Banh> LayQuanLy(string tuKhoa)
    {
        throw new NotSupportedException("Giỏ hàng không quản lý bánh.");
    }

    /// <summary>Kho giỏ không kiểm tra tên khi tạo bánh.</summary>
    public bool KiemTraTrungTen(string tenBanh)
    {
        throw new NotSupportedException("Giỏ hàng không tạo bánh.");
    }

    /// <summary>Kho giỏ không tạo sản phẩm.</summary>
    public int TaoBanh(Banh banh)
    {
        throw new NotSupportedException("Giỏ hàng không tạo bánh.");
    }

    /// <summary>Kho giỏ không sửa thông tin kinh doanh.</summary>
    public void CapNhatThongTin(Banh banh)
    {
        throw new NotSupportedException("Giỏ hàng không sửa bánh.");
    }

    /// <summary>Kho giỏ không đổi trạng thái bán.</summary>
    public void DoiTrangThaiBan(int maBanh, string trangThaiMoi)
    {
        throw new NotSupportedException("Giỏ hàng không đổi trạng thái bánh.");
    }
    /// <summary>Giỏ hàng không điều chỉnh tồn vật lý.</summary>
    public bool DieuChinhTon(int maBanh, int soLuongThayDoi)
    {
        throw new NotSupportedException("Giỏ hàng không điều chỉnh tồn.");
    }

    /// <summary>Giỏ không chốt bán; chỉ xử lý giao thành công mới được chốt.</summary>
    public void ChotSoLuongBan(int maBanh, int soLuong)
    {
        throw new NotSupportedException("Giỏ hàng không chốt bán.");
    }

    /// <summary>Giỏ hàng không hoàn lượng giữ; nghiệp vụ này thuộc xử lý đơn.</summary>
    public void HoanSoLuong(int maBanh, int soLuong)
    {
        throw new NotSupportedException("Giỏ hàng không hoàn lượng giữ.");
    }

    public List<MucGioHang> CacMuc { get; } = [];
    public int SoLanGhi { get; private set; }
    public string TrangThaiBanh { get; set; } = "DANG_BAN";
    public string TrangThaiDanhMuc { get; set; } = "ACTIVE";
    public bool CoTonBanh { get; set; } = true;
    public bool LoiKhiGhi { get; set; }

    /// <summary>Tạo giỏ có phụ thuộc đầy đủ mà không mở kết nối SQL.</summary>
    public GioHang TaoGio(int maGio = 0)
    {
        return new GioHang(this, TaoMuc(1, 0, 0)) { MaGioHang = maGio, MaKhachHang = 20 };
    }

    /// <summary>Tạo mục dùng lớp bánh thật và các kho thử.</summary>
    public MucGioHang TaoMuc(int maBanh, int soLuong, decimal donGia)
    {
        return new MucGioHang(this, new Banh(this), this, this)
        {
            MaGioHang = 10, MaBanh = maBanh, SoLuong = soLuong, DonGiaTamTinh = donGia
        };
    }

    /// <summary>Trả giỏ thử khi cần đọc theo khách.</summary>
    public GioHang? TimTheoKhach(int maKhachHang)
    {
        return TaoGio(10);
    }

    /// <summary>Kho thử không có cạnh tranh; khóa thật được kiểm tra ở API với SQL Server.</summary>
    public void KhoaTheoKhach(int maKhachHang)
    {
    }

    /// <summary>Lưu nguyên số lượng Domain đưa xuống, không tự cộng hoặc kiểm tra tồn.</summary>
    public int LuuMuc(int maKhachHang, MucGioHang muc)
    {
        KiemTraLoiGhi();
        CacMuc.RemoveAll(dong => dong.MaBanh == muc.MaBanh);
        muc.MaGioHang = 10;
        CacMuc.Add(muc);
        SoLanGhi++;
        return 10;
    }

    /// <summary>Xóa mục theo khóa ghép sau khi Domain đã kiểm tra mục tồn tại.</summary>
    public void XoaBanh(int maGioHang, int maBanh)
    {
        KiemTraLoiGhi();
        CacMuc.RemoveAll(muc => muc.MaGioHang == maGioHang && muc.MaBanh == maBanh);
        SoLanGhi++;
    }

    /// <summary>Đọc bản sao danh sách, giữ đối tượng để phát hiện sửa nhầm trước khi lưu thành công.</summary>
    public List<MucGioHang> LayTheoGio(int maGioHang)
    {
        return CacMuc.Where(muc => muc.MaGioHang == maGioHang).ToList();
    }

    /// <summary>Tìm mục thử theo cả mã giỏ lẫn mã bánh.</summary>
    public MucGioHang? TimMuc(int maGioHang, int maBanh)
    {
        return CacMuc.Find(muc => muc.MaGioHang == maGioHang && muc.MaBanh == maBanh);
    }

    /// <summary>Lưu trực tiếp số lượng; mọi kiểm tra nghiệp vụ phải đã chạy trong MucGioHang.</summary>
    public void CapNhatSoLuong(int maGioHang, int maBanh, int soLuongMoi)
    {
        KiemTraLoiGhi();
        MucGioHang muc = TimMuc(maGioHang, maBanh)!;
        muc.SoLuong = soLuongMoi;
        SoLanGhi++;
    }

    /// <summary>Giả lập lỗi ghi trước khi thay đổi bất kỳ dữ liệu nào.</summary>
    private void KiemTraLoiGhi()
    {
        if (LoiKhiGhi)
        {
            throw new InvalidOperationException("Lỗi ghi giả lập.");
        }
    }

    /// <summary>Cung cấp một bánh có trạng thái thay đổi được cho kiểm tra.</summary>
    Banh? IKhoBanh.TimTheoMa(int maBanh)
    {
        return new Banh(this) { MaBanh = maBanh, MaDanhMuc = 1, TrangThaiBan = TrangThaiBanh };
    }

    /// <summary>Các trường hợp này không dùng truy vấn danh sách bánh.</summary>
    public List<Banh> LayDangBan()
    {
        throw new NotSupportedException();
    }

    /// <summary>Kiểm tra giỏ không sử dụng tìm kiếm UC-05.</summary>
    public List<Banh> TimKiem(string tuKhoa, int? maDanhMuc)
    {
        throw new NotSupportedException();
    }

    /// <summary>Cung cấp danh mục thử; dùng triển khai tường minh vì hai kho có cùng tên TimTheoMa.</summary>
    DanhMucBanh? IKhoDanhMucBanh.TimTheoMa(int maDanhMuc)
    {
        return new DanhMucBanh(this) { MaDanhMuc = maDanhMuc, TrangThai = TrangThaiDanhMuc };
    }

    /// <summary>Các trường hợp này không dùng truy vấn danh sách danh mục.</summary>
    public List<DanhMucBanh> LayDangHoatDong()
    {
        throw new NotSupportedException();
    }

    /// <summary>Cung cấp khả dụng bằng 8 trừ 3, hoặc không có dòng tồn.</summary>
    public Dictionary<int, TonBanh> LayTheoCacBanh(List<int> cacMaBanh)
    {
        Dictionary<int, TonBanh> ketQua = [];
        if (CoTonBanh)
        {
            foreach (int maBanh in cacMaBanh)
            {
                ketQua.Add(maBanh, new TonBanh { MaBanh = maBanh, SoLuongHienCo = 8, SoLuongDangGiu = 3 });
            }
        }

        return ketQua;
    }

    /// <summary>Kiểm tra giỏ không giữ tồn; gọi vào đây là sai phạm vi UC-07.</summary>
    public bool GiuSoLuong(int maBanh, int soLuong)
    {
        throw new NotSupportedException();
    }
}
