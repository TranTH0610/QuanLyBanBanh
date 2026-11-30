using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC09_KetQuaGiaoHang;

/// <summary>Kho theo dõi dùng SQL thật để kiểm tra thứ tự sequence và rollback sau ghi lịch sử.</summary>
internal sealed class KhoGiaoTheoDoi : IKhoLanGiao, IKhoDonHang, IKhoPhieuThuCOD, IKhoTonBanh, IKhoLichSuDon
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
    /// <summary>Chuyển tiếp đọc lịch sử lần giao của UC-13.</summary>
    List<LanGiao> IKhoLanGiao.LayTheoDon(int maDonHang)
    {
        return lan.LayTheoDon(maDonHang);
    }

    /// <summary>Chuyển tiếp tạo phân công của UC-13.</summary>
    public int TaoLanGiao(LanGiao lanGiao)
    {
        return lan.TaoLanGiao(lanGiao);
    }
    /// <summary>Chuyển tiếp truy vấn báo cáo mới để giữ hợp đồng kho dùng chung.</summary>
    public List<DonHang> LocTheoThoiGian(DateTime tuNgay, DateTime denNgay, string trangThai)
    {
        return don.LocTheoThoiGian(tuNgay, denNgay, trangThai);
    }
    /// <summary>Chuyển tiếp phép tra cứu phiếu dùng chung với UC-10.</summary>
    public List<PhieuThuCOD> LayTheoKhoangNgay(DateTime tuNgay, DateTime denNgay)
    {
        return phieu.LayTheoKhoangNgay(tuNgay, denNgay);
    }

    /// <summary>Chuyển tiếp đọc theo mã phiếu.</summary>
    public PhieuThuCOD? TimTheoMa(int maPhieuThu)
    {
        return phieu.TimTheoMa(maPhieuThu);
    }

    private readonly KhoLanGiao lan;
    private readonly KhoDonHang don;
    private readonly KhoPhieuThuCOD phieu;
    private readonly KhoTonBanh ton;
    private readonly KhoLichSuDon lichSu;
    public List<string> CacLoiGoi { get; } = new();
    public bool LoiSauLichSu { get; set; }

    /// <summary>Cùng bộ kết nối/giao dịch cho mọi thao tác thật.</summary>
    public KhoGiaoTheoDoi(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDich)
    {
        lan = new KhoLanGiao(ketNoi, giaoDich);
        don = new KhoDonHang(ketNoi, giaoDich);
        phieu = new KhoPhieuThuCOD(ketNoi, giaoDich);
        ton = new KhoTonBanh(ketNoi, giaoDich);
        lichSu = new KhoLichSuDon(ketNoi, giaoDich);
    }

    /// <summary>Tra hồ sơ thật, không ảnh hưởng danh sách lời gọi nghiệp vụ trong sequence.</summary>
    public int TimNguoiGiaoTheoTaiKhoan(int maTaiKhoan)
    {
        return lan.TimNguoiGiaoTheoTaiKhoan(maTaiKhoan);
    }

    /// <summary>Quan sát lấy phân công trước khi đọc đơn.</summary>
    public List<LanGiao> LayTheoNguoiGiao(int maNguoiGiaoHang)
    {
        CacLoiGoi.Add("LayPhanCong");
        return lan.LayTheoNguoiGiao(maNguoiGiaoHang);
    }

    /// <summary>Gắn kho theo dõi để quan sát phương thức ghi trên chính đối tượng Domain.</summary>
    public LanGiao? TimLanGiao(int maLanGiao)
    {
        CacLoiGoi.Add("TimLan");
        LanGiao? ketQua = lan.TimLanGiao(maLanGiao);
        if (ketQua is null)
        {
            return null;
        }

        return new LanGiao(this)
        {
            MaLanGiao = ketQua.MaLanGiao,
            MaDonHang = ketQua.MaDonHang,
            MaNguoiGiaoHang = ketQua.MaNguoiGiaoHang,
            LanThu = ketQua.LanThu,
            KetQuaLanGiao = ketQua.KetQuaLanGiao,
            LyDoThatBai = ketQua.LyDoThatBai,
            ThoiDiemBanGiao = ketQua.ThoiDiemBanGiao,
            ThoiDiemKetQua = ketQua.ThoiDiemKetQua
        };
    }

    /// <summary>Khóa bằng SQL thật, không bỏ qua điều kiện cạnh tranh.</summary>
    public void KhoaLanGiao(int maLanGiao, int maNguoiGiaoHang)
    {
        lan.KhoaLanGiao(maLanGiao, maNguoiGiaoHang);
    }

    /// <summary>Quan sát kết quả được ghi trước phiếu thu/đơn.</summary>
    public bool GhiKetQua(int maLanGiao, int maNguoiGiaoHang, string ketQua, string? lyDo, DateTime thoiDiem)
    {
        CacLoiGoi.Add(ketQua == "THANH_CONG" ? "LanThanhCong" : "LanThatBai");
        return lan.GhiKetQua(maLanGiao, maNguoiGiaoHang, ketQua, lyDo, thoiDiem);
    }

    /// <summary>Gắn kho theo dõi để quan sát HoanThanh/GhiNhanGiaoThatBai trên đơn.</summary>
    public DonHang? TimTheoMaId(int maDonHang)
    {
        CacLoiGoi.Add("TimDon");
        DonHang? ketQua = don.TimTheoMaId(maDonHang);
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

    /// <summary>Quan sát đổi đơn sau kết quả lần giao và phiếu thu nếu thành công.</summary>
    public bool GhiKetQuaGiao(int maDonHang, string trangThaiDen)
    {
        CacLoiGoi.Add(trangThaiDen == "HOAN_THANH" ? "HoanThanh" : "DonThatBai");
        return don.GhiKetQuaGiao(maDonHang, trangThaiDen);
    }

    /// <summary>Quan sát kiểm tra phiếu thu trước thao tác ghi.</summary>
    public PhieuThuCOD? TimTheoLanGiao(int maLanGiao)
    {
        CacLoiGoi.Add("TimPhieu");
        return phieu.TimTheoLanGiao(maLanGiao);
    }

    /// <summary>Chuyển tiếp kiểm tra tiền trên database trong cùng transaction.</summary>
    public decimal? LayTongCODCanThu(int maLanGiao, int maNguoiGiao)
    {
        return phieu.LayTongCODCanThu(maLanGiao, maNguoiGiao);
    }

    /// <summary>Ghi phiếu thu thật để lỗi bước sau phải rollback cả tiền.</summary>
    public int TaoPhieuThu(PhieuThuCOD phieuThu)
    {
        CacLoiGoi.Add("TaoPhieu");
        return phieu.TaoPhieuThu(phieuThu);
    }

    /// <summary>Gắn kho theo dõi cho từng tồn trước khi chốt bán.</summary>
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

    /// <summary>Chốt thật để kiểm tra rollback cả hiện có và đang giữ.</summary>
    public void ChotSoLuongBan(int maBanh, int soLuong)
    {
        CacLoiGoi.Add("ChotBan");
        ton.ChotSoLuongBan(maBanh, soLuong);
    }

    /// <summary>Ghi thật rồi chèn lỗi để chứng minh không giữ lại một phần dữ liệu.</summary>
    public void GhiChuyenTrangThai(LichSuDon suKien)
    {
        CacLoiGoi.Add("LichSu");
        lichSu.GhiChuyenTrangThai(suKien);
        if (LoiSauLichSu)
        {
            throw new InvalidOperationException("Lỗi thử sau ghi lịch sử.");
        }
    }

    /// <summary>Chuyển tiếp đọc lịch sử dùng chung.</summary>
    public List<LichSuDon> LayTheoDon(int maDonHang)
    {
        return lichSu.LayTheoDon(maDonHang);
    }

    /// <summary>Chuyển tiếp đọc theo khách của hợp đồng dùng chung.</summary>
    public List<DonHang> LayTheoKhach(int maKhachHang)
    {
        return don.LayTheoKhach(maKhachHang);
    }

    /// <summary>Chuyển tiếp hủy, không thuộc luồng giao hàng.</summary>
    public bool HuyDon(int maDonHang, int maKhachHang)
    {
        return don.HuyDon(maDonHang, maKhachHang);
    }

    /// <summary>Chuyển tiếp tạo đơn.</summary>
    public int TaoDon(DonHang donHang)
    {
        return don.TaoDon(donHang);
    }

    /// <summary>Chuyển tiếp lưu tổng đơn.</summary>
    public void LuuTongCOD(int maDonHang, decimal tongCOD)
    {
        don.LuuTongCOD(maDonHang, tongCOD);
    }

    /// <summary>Chuyển tiếp kết quả đặt bánh.</summary>
    public DonHang? TimKetQua(string maDon, int maKhachHang, bool trongGiaoDich)
    {
        return don.TimKetQua(maDon, maKhachHang, trongGiaoDich);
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

    /// <summary>Chuyển tiếp hoàn lượng giữ.</summary>
    public void HoanSoLuong(int maBanh, int soLuong)
    {
        ton.HoanSoLuong(maBanh, soLuong);
    }

    /// <summary>Chuyển tiếp giữ lượng.</summary>
    public bool GiuSoLuong(int maBanh, int soLuong)
    {
        return ton.GiuSoLuong(maBanh, soLuong);
    }
}
