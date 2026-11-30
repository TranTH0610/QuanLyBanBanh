using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.NguoiGiaoHang.UC09_KetQuaGiaoHang;
using LoViSong.Domain;

namespace LoViSong.BLL.NguoiGiaoHang.UC09_KetQuaGiaoHang;

/// <summary>Control UC-09 theo hình 3.34–3.36, giữ nguyên các lời gọi nghiệp vụ trong sequence.</summary>
public sealed class DichVuKetQuaGiaoHang
{
    private readonly LanGiao lopLanGiao;
    private readonly DonHang lopDon;
    private readonly ChiTietDon lopChiTiet;
    private readonly PhieuThuCOD lopPhieuThu;
    private readonly LichSuDon lopLichSu;
    private readonly IKhoLanGiao khoLan;
    private readonly IKhoTonBanh khoTon;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các lớp dùng chung và phụ thuộc kỹ thuật đã được người dùng duyệt.</summary>
    public DichVuKetQuaGiaoHang(LanGiao lan, DonHang don, ChiTietDon chiTiet, PhieuThuCOD phieuThu,
        LichSuDon lichSu, IKhoLanGiao khoLanGiao, IKhoTonBanh khoTonBanh, IGiaoDichDuLieu giaoDichDuLieu)
    {
        lopLanGiao = lan;
        lopDon = don;
        lopChiTiet = chiTiet;
        lopPhieuThu = phieuThu;
        lopLichSu = lichSu;
        khoLan = khoLanGiao;
        khoTon = khoTonBanh;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Lấy phân công trước, sau đó mới đọc đơn tương ứng; chưa có phân công trả danh sách trống.</summary>
    public List<PhanHoiLanGiao> XemDanhSach(int maTaiKhoan)
    {
        int maNguoiGiao = LayNguoiGiao(maTaiKhoan);
        List<LanGiao> cacLan = lopLanGiao.LayTheoNguoiGiao(maNguoiGiao);
        List<PhanHoiLanGiao> ketQua = new();
        foreach (LanGiao lan in cacLan)
        {
            DonHang don = lopDon.TimTheoMaId(lan.MaDonHang)
                ?? throw new InvalidOperationException("Thiếu dữ liệu đơn được phân công.");
            ketQua.Add(TaoPhanHoi(lan, don));
        }

        return ketQua;
    }

    /// <summary>Chỉ trả chi tiết sau khi xác nhận lần giao thuộc người đăng nhập.</summary>
    public PhanHoiLanGiao XemChiTiet(int maTaiKhoan, int maLanGiao)
    {
        int maNguoiGiao = LayNguoiGiao(maTaiKhoan);
        LanGiao lan = LayLanDungChu(maLanGiao, maNguoiGiao);
        DonHang don = lopDon.TimTheoMaId(lan.MaDonHang)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn được phân công.");
        return TaoPhanHoi(lan, don);
    }

    /// <summary>Giao thành công → phiếu thu → hoàn thành đơn → chốt tồn → lịch sử trong một transaction.</summary>
    public void XacNhanThanhCong(int maTaiKhoan, int maLanGiao, decimal soTienThu, bool daGiaoVaThuTien)
    {
        if (!daGiaoVaThuTien)
        {
            throw new ArgumentException("Cần xác nhận đã giao bánh và kiểm đếm đủ tiền mặt.");
        }

        int maNguoiGiao = LayNguoiGiao(maTaiKhoan);
        giaoDich.ThucHien(() =>
        {
            khoLan.KhoaLanGiao(maLanGiao, maNguoiGiao);
            LanGiao lan = LayLanDungChu(maLanGiao, maNguoiGiao);
            DonHang don = lopDon.TimTheoMaId(lan.MaDonHang)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn được phân công.");
            PhieuThuCOD? daThu = lopPhieuThu.TimTheoLanGiao(maLanGiao);
            if (lan.KetQuaLanGiao != "DANG_GIAO" || don.TrangThaiDon != "DANG_GIAO" || daThu is not null)
            {
                throw new InvalidOperationException("Lần giao đã được xử lý hoặc đơn không còn đang giao.");
            }

            if (soTienThu != don.TongCOD || soTienThu < 0 || decimal.Round(soTienThu, 2) != soTienThu)
            {
                throw new ArgumentException("Số tiền thực thu phải bằng đúng tổng COD của đơn.");
            }

            List<ChiTietDon> cacMuc = lopChiTiet.LayTheoDon(don.MaDonHang);
            if (cacMuc.Count == 0 || cacMuc.Sum(muc => muc.TinhThanhTien()) + don.PhiGiaoHang != don.TongCOD)
            {
                throw new InvalidOperationException("Chi tiết hoặc tổng COD chưa nhất quán. Chưa thể hoàn thành đơn.");
            }

            // Đọc tồn trước khi ghi để không mở kết nối đọc lại dòng đang do chính transaction giữ khóa.
            Dictionary<int, TonBanh> cacTon = khoTon.LayTheoCacBanh(cacMuc.Select(muc => muc.MaBanh).ToList());
            lan.GhiNhanGiaoThanhCong(DateTime.UtcNow);
            lopPhieuThu.TaoPhieuThu(maLanGiao, soTienThu, maNguoiGiao);
            don.HoanThanh();
            foreach (ChiTietDon muc in cacMuc.OrderBy(muc => muc.MaBanh))
            {
                if (!cacTon.TryGetValue(muc.MaBanh, out TonBanh? ton))
                {
                    throw new InvalidOperationException("Thiếu dữ liệu tồn. Giao dịch đã được hoàn tác.");
                }

                ton.ChotSoLuongBan(muc.SoLuongDat);
            }

            lopLichSu.GhiChuyenTrangThai(don.MaDonHang, "DANG_GIAO", "HOAN_THANH", maTaiKhoan,
                "Người giao xác nhận đã giao bánh và thu đủ tiền mặt COD.");
            return true;
        });
    }

    /// <summary>Ghi kết quả lần giao → giao thất bại trên đơn → lịch sử; giữ nguyên tồn và không ghi COD.</summary>
    public void BaoThatBai(int maTaiKhoan, int maLanGiao, string lyDo)
    {
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Length > 255)
        {
            throw new ArgumentException("Vui lòng nhập lý do giao thất bại, tối đa 255 ký tự.");
        }

        int maNguoiGiao = LayNguoiGiao(maTaiKhoan);
        giaoDich.ThucHien(() =>
        {
            khoLan.KhoaLanGiao(maLanGiao, maNguoiGiao);
            LanGiao lan = LayLanDungChu(maLanGiao, maNguoiGiao);
            DonHang don = lopDon.TimTheoMaId(lan.MaDonHang)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn được phân công.");
            if (lan.KetQuaLanGiao != "DANG_GIAO" || don.TrangThaiDon != "DANG_GIAO")
            {
                throw new InvalidOperationException("Lần giao đã được xử lý hoặc đơn không còn đang giao.");
            }

            lan.GhiNhanGiaoThatBai(lyDo, DateTime.UtcNow);
            don.GhiNhanGiaoThatBai();
            lopLichSu.GhiChuyenTrangThai(don.MaDonHang, "DANG_GIAO", "GIAO_THAT_BAI", maTaiKhoan, lyDo.Trim());
            return true;
        });
    }

    /// <summary>Lấy hồ sơ giao hàng đang hoạt động từ tài khoản, không nhận mã người giao do Web tự gán.</summary>
    private int LayNguoiGiao(int maTaiKhoan)
    {
        int ma = khoLan.TimNguoiGiaoTheoTaiKhoan(maTaiKhoan);
        if (ma <= 0)
        {
            throw new UnauthorizedAccessException("Tài khoản không có hồ sơ giao hàng đang hoạt động.");
        }

        return ma;
    }

    /// <summary>Không trả dữ liệu của người giao khác dù biết mã lần giao.</summary>
    private LanGiao LayLanDungChu(int maLanGiao, int maNguoiGiao)
    {
        LanGiao? lan = lopLanGiao.TimLanGiao(maLanGiao);
        if (lan is null || lan.MaNguoiGiaoHang != maNguoiGiao)
        {
            throw new KeyNotFoundException("Không tìm thấy lần giao được phân công cho bạn.");
        }

        return lan;
    }

    /// <summary>Dùng snapshot đơn/chi tiết và kết quả từng lần giao, không đọc dữ liệu mẫu trình duyệt.</summary>
    private PhanHoiLanGiao TaoPhanHoi(LanGiao lan, DonHang don)
    {
        List<ChiTietDon> cacMuc = lopChiTiet.LayTheoDon(don.MaDonHang);
        PhieuThuCOD? phieu = lan.KetQuaLanGiao == "THANH_CONG" ? lopPhieuThu.TimTheoLanGiao(lan.MaLanGiao) : null;
        return new PhanHoiLanGiao
        {
            MaLanGiao = lan.MaLanGiao,
            LanThu = lan.LanThu,
            KetQuaLanGiao = lan.KetQuaLanGiao,
            LyDoThatBai = lan.LyDoThatBai,
            ThoiDiemBanGiao = lan.ThoiDiemBanGiao,
            ThoiDiemKetQua = lan.ThoiDiemKetQua,
            SoTienDaThu = phieu?.SoTienThu,
            ChoPhepCapNhat = lan.KetQuaLanGiao == "DANG_GIAO" && don.TrangThaiDon == "DANG_GIAO",
            DonHang = new PhanHoiDonDaDat
            {
                MaDonHang = don.MaDonHang,
                MaDon = don.MaDon,
                TrangThaiDon = don.TrangThaiDon,
                NguoiNhan = don.NguoiNhan,
                SoDienThoaiNhan = don.SoDienThoaiNhan,
                DiaChiGiaoLucDat = don.DiaChiGiaoLucDat,
                GhiChu = don.GhiChu,
                PhiGiaoHang = don.PhiGiaoHang,
                TongCOD = don.TongCOD,
                ThoiDiemTao = don.ThoiDiemTao,
                CacMuc = cacMuc.Select(muc => new PhanHoiMucDatBanh
                {
                    MaBanh = muc.MaBanh,
                    TenBanh = muc.TenBanhLucDat,
                    DonGia = muc.DonGiaLucDat,
                    SoLuong = muc.SoLuongDat,
                    ThanhTien = muc.ThanhTien
                }).ToList()
            }
        };
    }
}
