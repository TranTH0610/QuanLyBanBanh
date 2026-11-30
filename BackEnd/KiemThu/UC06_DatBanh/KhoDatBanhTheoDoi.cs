using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC06_DatBanh;

/// <summary>Ghi thứ tự giữ/tạo/tính tổng và chèn lỗi chi tiết; transaction SQL thật phải hoàn tác toàn bộ.</summary>
internal sealed class KhoDatBanhTheoDoi : IKhoTonBanh, IKhoDonHang, IKhoChiTietDon
{
    /// <summary>Chuyển tiếp phần hợp đồng dùng chung được bổ sung cho giao hàng.</summary>
    public DonHang? TimTheoMaId(int maDonHang)
    {
        return don.TimTheoMaId(maDonHang);
    }

    /// <summary>Chuyển tiếp ghi kết quả giao.</summary>
    public bool GhiKetQuaGiao(int maDonHang, string trangThaiDen)
    {
        return don.GhiKetQuaGiao(maDonHang, trangThaiDen);
    }

    /// <summary>Chuyển tiếp chốt lượng bán.</summary>
    public void ChotSoLuongBan(int maBanh, int soLuong)
    {
        ton.ChotSoLuongBan(maBanh, soLuong);
    }

    private readonly KhoTonBanh ton;
    private readonly KhoDonHang don;
    private readonly KhoChiTietDon chiTiet;
    private int soChiTiet;
    public List<string> CacLoiGoi { get; } = new();
    public bool LoiChiTietThuHai { get; set; }

    /// <summary>Dùng cùng transaction thật cho ba kho; không tạo trigger hay sửa schema.</summary>
    public KhoDatBanhTheoDoi(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDich)
    {
        ton = new KhoTonBanh(ketNoi, giaoDich);
        don = new KhoDonHang(ketNoi, giaoDich);
        chiTiet = new KhoChiTietDon(ketNoi, giaoDich);
    }

    /// <summary>Gắn lại kho theo dõi cho đối tượng tồn để quan sát chính lời gọi giữ.</summary>
    public Dictionary<int, TonBanh> LayTheoCacBanh(List<int> cacMaBanh)
    {
        CacLoiGoi.Add("DocTon");
        return ton.LayTheoCacBanh(cacMaBanh).ToDictionary(muc => muc.Key, muc => new TonBanh(this)
        {
            MaBanh = muc.Value.MaBanh,
            SoLuongHienCo = muc.Value.SoLuongHienCo,
            SoLuongDangGiu = muc.Value.SoLuongDangGiu,
            ThoiDiemCapNhat = muc.Value.ThoiDiemCapNhat
        });
    }

    /// <summary>Giữ thật để lỗi sau đó phải rollback cả tồn.</summary>
    public bool GiuSoLuong(int maBanh, int soLuong)
    {
        CacLoiGoi.Add("GiuSoLuong");
        return ton.GiuSoLuong(maBanh, soLuong);
    }

    /// <summary>Ghi đơn thật sau bước giữ thành công.</summary>
    public int TaoDon(DonHang donHang)
    {
        CacLoiGoi.Add("TaoDon");
        return don.TaoDon(donHang);
    }

    /// <summary>Ghi tổng cuối sau các chi tiết.</summary>
    public void LuuTongCOD(int maDonHang, decimal tongCOD)
    {
        CacLoiGoi.Add("TinhTongCOD");
        don.LuuTongCOD(maDonHang, tongCOD);
    }

    /// <summary>Ghi một chi tiết thật rồi có thể chèn lỗi ở chi tiết tiếp theo.</summary>
    public void TaoChiTiet(ChiTietDon muc)
    {
        CacLoiGoi.Add("TaoChiTiet");
        soChiTiet++;
        if (LoiChiTietThuHai && soChiTiet == 2)
        {
            throw new InvalidOperationException("Lỗi thử ở chi tiết thứ hai.");
        }
        chiTiet.TaoChiTiet(muc);
    }

    /// <summary>Chuyển tiếp đọc kết quả chống gửi lặp.</summary>
    public DonHang? TimKetQua(string maDon, int maKhachHang, bool trongGiaoDich)
    {
        return don.TimKetQua(maDon, maKhachHang, trongGiaoDich);
    }

    /// <summary>Chuyển tiếp đọc chi tiết cùng kết nối khi cần.</summary>
    public List<ChiTietDon> DocKetQua(int maDonHang, bool trongGiaoDich)
    {
        return chiTiet.DocKetQua(maDonHang, trongGiaoDich);
    }

    /// <summary>Ghi lịch sử và dọn giỏ thật sau cùng.</summary>
    public void HoanTatDatDon(DonHang donHang, int maTaiKhoan, int maGioHang)
    {
        CacLoiGoi.Add("HoanTat");
        don.HoanTatDatDon(donHang, maTaiKhoan, maGioHang);
    }

    /// <summary>Giữ đúng khóa cạnh tranh của kho thật.</summary>
    public void KhoaBanh(int maBanh)
    {
        don.KhoaBanh(maBanh);
    }

    /// <summary>Chuyển tiếp hợp đồng đọc chung được bổ sung cho UC-08.</summary>
    public List<DonHang> LayTheoKhach(int maKhachHang)
    {
        return don.LayTheoKhach(maKhachHang);
    }

    /// <summary>Chuyển tiếp hủy có kiểm tra trạng thái.</summary>
    public bool HuyDon(int maDonHang, int maKhachHang)
    {
        return don.HuyDon(maDonHang, maKhachHang);
    }

    /// <summary>Chuyển tiếp hoàn lượng giữ dùng chung.</summary>
    public void HoanSoLuong(int maBanh, int soLuong)
    {
        ton.HoanSoLuong(maBanh, soLuong);
    }
}
