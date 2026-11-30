using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC05_TimKiemBanh;

/// <summary>Ghi thứ tự truy vấn danh mục/bánh rồi chuyển tới SQL thật, không thay dữ liệu.</summary>
internal sealed class KhoTimKiemTheoDoi : IKhoBanh, IKhoDanhMucBanh
{
    /// <summary>Chuyển tiếp đọc quản lý theo hợp đồng dùng chung UC-15.</summary>
    public List<Banh> LayQuanLy(string tuKhoa)
    {
        return khoBanh.LayQuanLy(tuKhoa);
    }

    /// <summary>Chuyển tiếp kiểm tra tên dùng chung.</summary>
    public bool KiemTraTrungTen(string tenBanh)
    {
        return khoBanh.KiemTraTrungTen(tenBanh);
    }

    /// <summary>Chuyển tiếp tạo bánh; kho thật yêu cầu giao dịch khi ghi.</summary>
    public int TaoBanh(Banh banh)
    {
        return khoBanh.TaoBanh(banh);
    }

    /// <summary>Chuyển tiếp cập nhật thông tin hiện hành.</summary>
    public void CapNhatThongTin(Banh banh)
    {
        khoBanh.CapNhatThongTin(banh);
    }

    /// <summary>Chuyển tiếp trạng thái bán dùng chung.</summary>
    public void DoiTrangThaiBan(int maBanh, string trangThaiMoi)
    {
        khoBanh.DoiTrangThaiBan(maBanh, trangThaiMoi);
    }
    private readonly KhoBanh khoBanh;
    private readonly KhoDanhMucBanh khoDanhMuc;
    public List<string> CacLoiGoi { get; } = new();

    /// <summary>Dùng chung kết nối chuẩn và hai kho đã có.</summary>
    public KhoTimKiemTheoDoi(SqlConnectionFactory boKetNoi)
    {
        khoBanh = new KhoBanh(boKetNoi);
        khoDanhMuc = new KhoDanhMucBanh(boKetNoi);
    }

    /// <summary>Phân biệt truy vấn tìm tên và lọc danh mục để kiểm tra thứ tự.</summary>
    public List<Banh> TimKiem(string tuKhoa, int? maDanhMuc)
    {
        CacLoiGoi.Add(maDanhMuc.HasValue ? "DocBanhTheoDanhMuc" : "DocBanhTheoTen");
        return khoBanh.TimKiem(tuKhoa, maDanhMuc);
    }

    /// <summary>Chuyển tiếp danh sách mặc định khi từ khóa rỗng.</summary>
    public List<Banh> LayDangBan()
    {
        return khoBanh.LayDangBan();
    }

    /// <summary>Giữ chức năng tìm bánh theo mã của hợp đồng dùng chung.</summary>
    Banh? IKhoBanh.TimTheoMa(int maBanh)
    {
        return khoBanh.TimTheoMa(maBanh);
    }

    /// <summary>Ghi nhận đúng bước kiểm tra danh mục của sequence.</summary>
    DanhMucBanh? IKhoDanhMucBanh.TimTheoMa(int maDanhMuc)
    {
        CacLoiGoi.Add("DocDanhMucTheoMa");
        return khoDanhMuc.TimTheoMa(maDanhMuc);
    }

    /// <summary>Danh mục cho các nút giao diện là truy vấn bổ sung, không thay bước kiểm tra theo mã.</summary>
    public List<DanhMucBanh> LayDangHoatDong()
    {
        return khoDanhMuc.LayDangHoatDong();
    }
}
