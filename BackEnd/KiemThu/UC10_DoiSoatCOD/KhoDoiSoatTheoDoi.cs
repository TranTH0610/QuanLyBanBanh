using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC10_DoiSoatCOD;

/// <summary>Chuyển tiếp SQL thật, chỉ ghi dấu thông điệp và chèn lỗi sau nhật ký.</summary>
internal sealed class KhoDoiSoatTheoDoi : IKhoPhieuThuCOD, IKhoDoiSoatCOD, IKhoNhatKyQuanTri
{
    private readonly KhoPhieuThuCOD phieu;
    private readonly KhoDoiSoatCOD doiSoat;
    private readonly KhoNhatKyQuanTri nhatKy;
    public List<string> CacLoiGoi { get; } = new();
    public bool LoiSauNhatKy { get; set; }

    /// <summary>Dùng chung kết nối/giao dịch với các dịch vụ thật.</summary>
    public KhoDoiSoatTheoDoi(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDich)
    {
        phieu = new(ketNoi, giaoDich);
        doiSoat = new(ketNoi, giaoDich);
        nhatKy = new(ketNoi, giaoDich);
    }

    /// <summary>Theo dõi đọc danh sách theo sequence 3.37.</summary>
    public List<PhieuThuCOD> LayTheoKhoangNgay(DateTime tuNgay, DateTime denNgay)
    {
        CacLoiGoi.Add("LayTheoKhoangNgay");
        return phieu.LayTheoKhoangNgay(tuNgay, denNgay);
    }

    /// <summary>Theo dõi tìm phiếu trước khi đọc đối soát.</summary>
    public PhieuThuCOD? TimTheoMa(int maPhieu)
    {
        CacLoiGoi.Add("TimPhieu");
        return phieu.TimTheoMa(maPhieu);
    }

    /// <summary>Chuyển tiếp phép đọc UC-09 không thuộc luồng kiểm tra này.</summary>
    public PhieuThuCOD? TimTheoLanGiao(int maLan)
    {
        return phieu.TimTheoLanGiao(maLan);
    }

    /// <summary>Chuyển tiếp điều kiện thu UC-09.</summary>
    public decimal? LayTongCODCanThu(int maLan, int maNguoi)
    {
        return phieu.LayTongCODCanThu(maLan, maNguoi);
    }

    /// <summary>Chuyển tiếp tạo phiếu UC-09.</summary>
    public int TaoPhieuThu(PhieuThuCOD giaTri)
    {
        return phieu.TaoPhieuThu(giaTri);
    }

    /// <summary>Chuyển tiếp kiểm tra hồ sơ/loại nhân viên.</summary>
    public int TimNhanVienTheoTaiKhoan(int maTaiKhoan, string vaiTro)
    {
        return doiSoat.TimNhanVienTheoTaiKhoan(maTaiKhoan, vaiTro);
    }

    /// <summary>Gắn entity vào kho theo dõi để kiểm tra thứ tự cập nhật.</summary>
    public DoiSoatCOD? TimTheoPhieu(int maPhieu)
    {
        CacLoiGoi.Add("TimDoiSoat");
        var goc = doiSoat.TimTheoPhieu(maPhieu);
        if (goc is null) return null;
        return new DoiSoatCOD(this)
        {
            MaDoiSoat = goc.MaDoiSoat,
            MaPhieuThu = goc.MaPhieuThu,
            SoTienBanGiao = goc.SoTienBanGiao,
            KetQuaDoiSoat = goc.KetQuaDoiSoat,
            HuongXuLy = goc.HuongXuLy,
            ThoiDiemDoiSoat = goc.ThoiDiemDoiSoat,
            MaNguoiDoiSoat = goc.MaNguoiDoiSoat
        };
    }

    /// <summary>Đọc tiền từ phiếu thật.</summary>
    public decimal? LaySoTienDaThu(int maPhieu)
    {
        return doiSoat.LaySoTienDaThu(maPhieu);
    }

    /// <summary>Theo dõi ghi bàn giao một lần.</summary>
    public int GhiNhanBanGiao(DoiSoatCOD giaTri)
    {
        CacLoiGoi.Add("GhiNhanBanGiao");
        return doiSoat.GhiNhanBanGiao(giaTri);
    }

    /// <summary>Theo dõi cập nhật trước nhật ký.</summary>
    public bool CapNhatKetQua(int ma, string ketQua, string? huongXuLy, int nguoi, DateTime daDoc, DateTime moi)
    {
        CacLoiGoi.Add("CapNhatKetQua");
        return doiSoat.CapNhatKetQua(ma, ketQua, huongXuLy, nguoi, daDoc, moi);
    }

    /// <summary>Khóa đúng giao dịch thật trước khi đọc.</summary>
    public void KhoaTheoPhieu(int maPhieu)
    {
        doiSoat.KhoaTheoPhieu(maPhieu);
    }

    /// <summary>Chuyển tiếp thông tin hiển thị.</summary>
    public (string MaDon, string NguoiGiao)? LayThongTinPhieu(int maPhieu)
    {
        return doiSoat.LayThongTinPhieu(maPhieu);
    }

    /// <summary>Đọc tên hồ sơ thật.</summary>
    public string LayTenNhanVien(int maNguoi)
    {
        return doiSoat.LayTenNhanVien(maNguoi);
    }

    /// <summary>Chèn lỗi sau INSERT thật để chứng minh rollback cả hai bảng.</summary>
    public void GhiNhatKy(NhatKyQuanTri giaTri)
    {
        CacLoiGoi.Add("GhiNhatKy");
        nhatKy.GhiNhatKy(giaTri);
        if (LoiSauNhatKy) throw new InvalidOperationException("Lỗi thử sau nhật ký.");
    }

    /// <summary>Chuyển tiếp lịch sử của riêng khoản đối soát.</summary>
    public List<NhatKyQuanTri> LayLichSuDoiSoat(int ma)
    {
        return nhatKy.LayLichSuDoiSoat(ma);
    }
}
