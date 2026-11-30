using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC08_TheoDoiVaHuyDon;

/// <summary>Đọc/ghi SQL thật; quan sát sequence, chèn lỗi sau ghi lịch sử để xác minh rollback.</summary>
internal sealed class KhoHuyDonTheoDoi : IKhoDonHang, IKhoChiTietDon, IKhoTonBanh, IKhoLichSuDon
{
    /// <summary>Chuyển tiếp khởi tạo tồn để tương thích kho dùng chung UC-15.</summary>
    public void KhoiTaoTon(int maBanh, int soLuongBanDau)
    {
        ton.KhoiTaoTon(maBanh, soLuongBanDau);
    }
    /// <summary>Chuyển tiếp khóa đơn dùng chung với UC-13.</summary>
    public void KhoaXuLyDon(int maDonHang)
    {
        don.KhoaXuLyDon(maDonHang);
    }

    /// <summary>Chuyển tiếp điều kiện chuyển trạng thái của nhân viên.</summary>
    public bool ChuyenTrangThai(int maDonHang, string trangThaiTu, string trangThaiDen)
    {
        return don.ChuyenTrangThai(maDonHang, trangThaiTu, trangThaiDen);
    }

    /// <summary>Chuyển tiếp kiểm tra thu COD trên mọi lần giao của đơn.</summary>
    public bool DaCoThuCOD(int maDonHang)
    {
        return don.DaCoThuCOD(maDonHang);
    }

    /// <summary>Chuyển tiếp điều chỉnh tồn cho hợp đồng dùng chung.</summary>
    public bool DieuChinhTon(int maBanh, int soLuongThayDoi)
    {
        return ton.DieuChinhTon(maBanh, soLuongThayDoi);
    }
    /// <summary>Chuyển tiếp truy vấn báo cáo mới để giữ hợp đồng kho dùng chung.</summary>
    public List<DonHang> LocTheoThoiGian(DateTime tuNgay, DateTime denNgay, string trangThai)
    {
        return don.LocTheoThoiGian(tuNgay, denNgay, trangThai);
    }
    /// <summary>Chuyển tiếp đọc chi tiết thực bán, không thuộc luồng kiểm tra cũ.</summary>
    public List<ChiTietDon> LayChiTietDaBan(DateTime tuNgay, DateTime denNgay)
    {
        return chiTiet.LayChiTietDaBan(tuNgay, denNgay);
    }
    /// <summary>Chuyển tiếp hợp đồng đọc đơn dùng chung UC-09.</summary>
    public DonHang? TimTheoMaId(int maDonHang)
    {
        return don.TimTheoMaId(maDonHang);
    }

    /// <summary>Chuyển tiếp hợp đồng ghi kết quả giao dùng chung.</summary>
    public bool GhiKetQuaGiao(int maDonHang, string trangThaiDen)
    {
        return don.GhiKetQuaGiao(maDonHang, trangThaiDen);
    }

    /// <summary>Chuyển tiếp chốt bán, không thuộc luồng hủy.</summary>
    public void ChotSoLuongBan(int maBanh, int soLuong)
    {
        ton.ChotSoLuongBan(maBanh, soLuong);
    }

    private readonly KhoDonHang don;
    private readonly KhoChiTietDon chiTiet;
    private readonly KhoTonBanh ton;
    private readonly KhoLichSuDon lichSu;
    public List<string> CacLoiGoi { get; } = new();
    public bool GayLoiLichSu { get; set; }
    public Action? TruocKhiHuy { get; set; }

    /// <summary>Dùng cùng giao dịch SQL cho mọi kho.</summary>
    public KhoHuyDonTheoDoi(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDich)
    {
        don = new KhoDonHang(ketNoi, giaoDich);
        chiTiet = new KhoChiTietDon(ketNoi, giaoDich);
        ton = new KhoTonBanh(ketNoi, giaoDich);
        lichSu = new KhoLichSuDon(ketNoi, giaoDich);
    }

    /// <summary>Gắn kho theo dõi vào đơn đọc để quan sát lời gọi HuyDon của Domain.</summary>
    public DonHang? TimKetQua(string maDon, int maKhachHang, bool trongGiaoDich)
    {
        CacLoiGoi.Add("TimDon");
        DonHang? ketQua = don.TimKetQua(maDon, maKhachHang, trongGiaoDich);
        if (ketQua is null)
        {
            return null;
        }

        return new DonHang(this)
        {
            MaDonHang = ketQua.MaDonHang,
            MaDon = ketQua.MaDon,
            MaKhachHang = ketQua.MaKhachHang,
            TrangThaiDon = ketQua.TrangThaiDon,
            NguoiNhan = ketQua.NguoiNhan,
            SoDienThoaiNhan = ketQua.SoDienThoaiNhan,
            DiaChiGiaoLucDat = ketQua.DiaChiGiaoLucDat,
            GhiChu = ketQua.GhiChu,
            PhiGiaoHang = ketQua.PhiGiaoHang,
            TongCOD = ketQua.TongCOD,
            ThoiDiemTao = ketQua.ThoiDiemTao
        };
    }

    /// <summary>Ghi đổi trạng thái thật để các bước lỗi phải rollback.</summary>
    public bool HuyDon(int maDonHang, int maKhachHang)
    {
        CacLoiGoi.Add("HuyDon");
        TruocKhiHuy?.Invoke();
        return don.HuyDon(maDonHang, maKhachHang);
    }

    /// <summary>Đọc chi tiết trước khi hủy theo sequence.</summary>
    public List<ChiTietDon> DocKetQua(int maDonHang, bool trongGiaoDich)
    {
        CacLoiGoi.Add("DocChiTiet");
        return chiTiet.DocKetQua(maDonHang, trongGiaoDich);
    }

    /// <summary>Gắn kho theo dõi để quan sát mỗi lần hoàn lượng.</summary>
    public Dictionary<int, TonBanh> LayTheoCacBanh(List<int> cacMaBanh)
    {
        return ton.LayTheoCacBanh(cacMaBanh).ToDictionary(muc => muc.Key, muc => new TonBanh(this)
        {
            MaBanh = muc.Value.MaBanh,
            SoLuongHienCo = muc.Value.SoLuongHienCo,
            SoLuongDangGiu = muc.Value.SoLuongDangGiu,
            ThoiDiemCapNhat = muc.Value.ThoiDiemCapNhat
        });
    }

    /// <summary>Hoàn lượng thật; không đổi tồn vật lý.</summary>
    public void HoanSoLuong(int maBanh, int soLuong)
    {
        CacLoiGoi.Add("HoanSoLuong");
        ton.HoanSoLuong(maBanh, soLuong);
    }

    /// <summary>Ghi thật rồi mới chèn lỗi để chứng minh rollback cả sự kiện vừa ghi.</summary>
    public void GhiChuyenTrangThai(LichSuDon suKien)
    {
        CacLoiGoi.Add("GhiLichSu");
        lichSu.GhiChuyenTrangThai(suKien);
        if (GayLoiLichSu)
        {
            throw new InvalidOperationException("Lỗi thử sau khi ghi lịch sử.");
        }
    }

    /// <summary>Đọc lịch sử sau khi đã xác nhận chủ đơn.</summary>
    public List<LichSuDon> LayTheoDon(int maDonHang)
    {
        CacLoiGoi.Add("DocLichSu");
        return lichSu.LayTheoDon(maDonHang);
    }

    /// <summary>Chuyển tiếp danh sách đơn dùng chung.</summary>
    public List<DonHang> LayTheoKhach(int maKhachHang)
    {
        return don.LayTheoKhach(maKhachHang);
    }

    /// <summary>Chuyển tiếp tạo đơn, ngoài phạm vi quan sát UC-08.</summary>
    public int TaoDon(DonHang donHang)
    {
        return don.TaoDon(donHang);
    }

    /// <summary>Chuyển tiếp lưu tổng.</summary>
    public void LuuTongCOD(int maDonHang, decimal tongCOD)
    {
        don.LuuTongCOD(maDonHang, tongCOD);
    }

    /// <summary>Chuyển tiếp hoàn tất đặt đơn.</summary>
    public void HoanTatDatDon(DonHang donHang, int maTaiKhoan, int maGioHang)
    {
        don.HoanTatDatDon(donHang, maTaiKhoan, maGioHang);
    }

    /// <summary>Chuyển tiếp khóa bánh.</summary>
    public void KhoaBanh(int maBanh)
    {
        don.KhoaBanh(maBanh);
    }

    /// <summary>Chuyển tiếp ghi chi tiết.</summary>
    public void TaoChiTiet(ChiTietDon muc)
    {
        chiTiet.TaoChiTiet(muc);
    }

    /// <summary>Chuyển tiếp giữ tồn.</summary>
    public bool GiuSoLuong(int maBanh, int soLuong)
    {
        return ton.GiuSoLuong(maBanh, soLuong);
    }
}
