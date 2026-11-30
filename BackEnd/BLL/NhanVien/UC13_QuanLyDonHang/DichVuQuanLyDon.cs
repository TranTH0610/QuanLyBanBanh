using LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;
using LoViSong.Contracts.Responses.NhanVien.UC13_QuanLyDonHang;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Domain;
using HoSoNhanVien = LoViSong.Domain.NhanVien;

namespace LoViSong.BLL.NhanVien.UC13_QuanLyDonHang;

/// <summary>Điều phối UC-13 theo sequence, dùng chung các entity và transaction hiện có.</summary>
public sealed class DichVuQuanLyDon
{
    private readonly DonHang lopDon;
    private readonly ChiTietDon lopChiTiet;
    private readonly LanGiao lopLan;
    private readonly HoSoNhanVien lopNhanVien;
    private readonly TaiKhoan lopTaiKhoan;
    private readonly LichSuDon lopLichSu;
    private readonly NhatKyTon lopNhatKyTon;
    private readonly IKhoDonHang khoDon;
    private readonly IKhoTonBanh khoTon;
    private readonly IKhoDoiSoatCOD khoDanhTinh;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận đúng các lớp/kho tham gia xử lý đơn, không sao chép nghiệp vụ theo UC.</summary>
    public DichVuQuanLyDon(DonHang don, ChiTietDon chiTiet, LanGiao lan, HoSoNhanVien nhanVien, TaiKhoan taiKhoan,
        LichSuDon lichSu, NhatKyTon nhatKyTon, IKhoDonHang khoDonHang, IKhoTonBanh khoTonBanh,
        IKhoDoiSoatCOD khoKiemTraDanhTinh, IGiaoDichDuLieu giaoDichDuLieu)
    {
        lopDon = don;
        lopChiTiet = chiTiet;
        lopLan = lan;
        lopNhanVien = nhanVien;
        lopTaiKhoan = taiKhoan;
        lopLichSu = lichSu;
        lopNhatKyTon = nhatKyTon;
        khoDon = khoDonHang;
        khoTon = khoTonBanh;
        khoDanhTinh = khoKiemTraDanhTinh;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>UC-13.1: đọc đơn theo trạng thái trước rồi lấy các dòng snapshot.</summary>
    public List<PhanHoiDonNhanVien> XemDanhSach(int maTaiKhoan, string trangThai, string? tuKhoa)
    {
        XacDinhNhanVien(maTaiKhoan);
        string tuDaChuanHoa = tuKhoa?.Trim() ?? "";
        if (tuDaChuanHoa.Length > 150)
        {
            throw new ArgumentException("Từ khóa tối đa 150 ký tự.");
        }

        var cacDon = lopDon.LayTheoTrangThai(trangThai);
        List<PhanHoiDonNhanVien> ketQua = new();
        foreach (var don in cacDon.OrderByDescending(don => don.ThoiDiemTao))
        {
            if ((don.MaDon + " " + don.NguoiNhan + " " + don.SoDienThoaiNhan)
                .Contains(tuDaChuanHoa, StringComparison.OrdinalIgnoreCase))
            {
                ketQua.Add(TaoPhanHoi(don, lopChiTiet.LayTheoDon(don.MaDonHang)));
            }
        }

        return ketQua;
    }

    /// <summary>Đọc lại trạng thái, chi tiết, lịch sử và tồn trước khi hiển thị thao tác.</summary>
    public PhanHoiDonNhanVien XemChiTiet(int maTaiKhoan, int maDon)
    {
        XacDinhNhanVien(maTaiKhoan);
        var don = lopDon.TimTheoMaId(maDon) ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng.");
        var cacMuc = lopChiTiet.LayTheoDon(maDon);
        var ketQua = TaoPhanHoi(don, cacMuc);
        ketQua.LichSu = lopLichSu.LayTheoDon(maDon).Select(dong => new PhanHoiLichSuDon
        {
            TrangThaiTu = dong.TrangThaiTu,
            TrangThaiDen = dong.TrangThaiDen,
            ThoiDiemChuyen = DateTime.SpecifyKind(dong.ThoiDiemChuyen, DateTimeKind.Utc),
            GhiChu = dong.GhiChu
        }).ToList();
        ketQua.CacLanGiao = lopLan.LayTheoDon(maDon).Select(lan => new PhanHoiLanGiaoNoiBo
        {
            MaLanGiao = lan.MaLanGiao,
            MaNguoiGiaoHang = lan.MaNguoiGiaoHang,
            LanThu = lan.LanThu,
            KetQua = lan.KetQuaLanGiao,
            LyDoThatBai = lan.LyDoThatBai,
            ThoiDiemBanGiao = lan.ThoiDiemBanGiao,
            ThoiDiemKetQua = lan.ThoiDiemKetQua
        }).ToList();
        ketQua.TongLuongDangGiu = khoTon.LayTheoCacBanh(cacMuc.Select(muc => muc.MaBanh).ToList())
            .ToDictionary(muc => muc.Key, muc => muc.Value.SoLuongDangGiu);
        return ketQua;
    }

    /// <summary>Chỉ trả người giao có cả hồ sơ và tài khoản còn hoạt động, đúng vai trò.</summary>
    public List<PhanHoiNguoiGiao> LayNguoiGiao(int maTaiKhoan)
    {
        XacDinhNhanVien(maTaiKhoan);
        List<PhanHoiNguoiGiao> ketQua = new();
        foreach (var nhanVien in lopNhanVien.LayDanhSach("ACTIVE"))
        {
            if (nhanVien.LoaiNhanVien != "GIAO_HANG")
            {
                continue;
            }
            var taiKhoan = lopTaiKhoan.TimTheoMa(nhanVien.MaTaiKhoan);
            if (taiKhoan?.VaiTro == "GIAO_HANG" && taiKhoan.KiemTraHoatDong())
            {
                ketQua.Add(new PhanHoiNguoiGiao { MaNhanVien = nhanVien.MaNhanVien, HoTen = nhanVien.HoTen });
            }
        }

        return ketQua;
    }

    /// <summary>UC-13.2: tìm đơn/chi tiết → quyết định → hoàn giữ nếu từ chối → lịch sử.</summary>
    public void QuyetDinh(int maTaiKhoan, int maDon, YeuCauQuyetDinhDon yeuCau)
    {
        if (!yeuCau.DongY.HasValue)
        {
            throw new ArgumentException("Cần chọn xác nhận hoặc từ chối.");
        }
        XuLyTrongGiaoDich(maTaiKhoan, maDon, (don, _) =>
        {
            var cacMuc = LayChiTietBatBuoc(maDon);
            don.XacNhanHoacTuChoi(yeuCau.DongY.Value, yeuCau.LyDo);
            if (!yeuCau.DongY.Value)
            {
                HoanLuongGiu(cacMuc);
            }

            lopLichSu.GhiChuyenTrangThai(maDon, "CHO_XAC_NHAN", don.TrangThaiDon, maTaiKhoan,
                yeuCau.DongY.Value ? "Nhân viên xác nhận; không giữ tồn thêm." : yeuCau.LyDo.Trim());
        });
    }

    /// <summary>UC-13.3: chỉ chuyển đơn đã xác nhận, không thay đổi tồn.</summary>
    public void BatDauChuanBi(int maTaiKhoan, int maDon)
    {
        XuLyTrongGiaoDich(maTaiKhoan, maDon, (don, _) =>
        {
            don.BatDauChuanBi();
            lopLichSu.GhiChuyenTrangThai(maDon, "DA_XAC_NHAN", "DANG_LAM", maTaiKhoan,
                "Bắt đầu lấy bánh thành phẩm, kiểm tra và đóng gói.");
        });
    }

    /// <summary>UC-13.4: đơn → người giao/kiểm tra → tạo lần → chuyển đang giao → lịch sử.</summary>
    public void BanGiao(int maTaiKhoan, int maDon, YeuCauBanGiaoDon yeuCau)
    {
        if (!yeuCau.DaBanGiaoThucTe)
        {
            throw new ArgumentException("Cần xác nhận đã đóng gói và bàn giao bánh thực tế.");
        }
        XuLyTrongGiaoDich(maTaiKhoan, maDon, (don, _) =>
        {
            KiemTraNguoiGiao(yeuCau.MaNguoiGiaoHang);
            if (don.TrangThaiDon != "DANG_LAM")
            {
                throw new InvalidOperationException("Đơn không ở trạng thái đang chuẩn bị.");
            }
            lopLan.TaoLanGiao(maDon, yeuCau.MaNguoiGiaoHang, 1);
            don.ChuyenDangGiao();
            lopLichSu.GhiChuyenTrangThai(maDon, "DANG_LAM", "DANG_GIAO", maTaiKhoan, "Đã đóng gói và bàn giao thực tế cho người giao.");
        });
    }

    /// <summary>UC-13.5: giữ lần giao cũ, kiểm tra chưa thu COD và xử lý đúng phương án đã duyệt.</summary>
    public void XuLyThatBai(int maTaiKhoan, int maDon, YeuCauXuLyGiaoThatBai yeuCau)
    {
        XuLyTrongGiaoDich(maTaiKhoan, maDon, (don, maNhanVien) =>
        {
            var cacLan = lopLan.LayTheoDon(maDon);
            if (cacLan.Count == 0 || cacLan[^1].KetQuaLanGiao != "THAT_BAI")
            {
                throw new InvalidOperationException("Lần giao gần nhất chưa có kết quả thất bại hợp lệ.");
            }

            var cacMuc = yeuCau.PhuongAn == "TRA_BANH" ? LayChiTietBatBuoc(maDon) : new List<ChiTietDon>();
            if (yeuCau.PhuongAn == "TRA_BANH")
            {
                KiemTraBanhTra(cacMuc, yeuCau);
            }
            if (yeuCau.PhuongAn == "GIAO_LAI")
            {
                if (!yeuCau.DaBanGiaoThucTe || !yeuCau.MaNguoiGiaoHang.HasValue)
                {
                    throw new ArgumentException("Cần chọn người giao và xác nhận bàn giao lại thực tế.");
                }
                KiemTraNguoiGiao(yeuCau.MaNguoiGiaoHang.Value);
            }

            don.XuLyGiaoThatBai(yeuCau.PhuongAn, yeuCau.GhiChu);
            if (yeuCau.PhuongAn == "GIAO_LAI")
            {
                lopLan.TaoLanGiao(maDon, yeuCau.MaNguoiGiaoHang!.Value, checked(cacLan[^1].LanThu + 1));
                don.ChuyenDangGiao();
            }
            else if (yeuCau.PhuongAn == "TRA_BANH")
            {
                XuLyTonTraVe(don.MaDon, cacMuc, yeuCau, maNhanVien);
            }

            if (yeuCau.PhuongAn == "CHO_XU_LY")
            {
                lopLichSu.GhiHuongXuLy(maDon, maTaiKhoan, yeuCau.GhiChu);
            }
            else
            {
                lopLichSu.GhiChuyenTrangThai(maDon, "GIAO_THAT_BAI", don.TrangThaiDon, maTaiKhoan, yeuCau.GhiChu.Trim());
            }
        });
    }

    /// <summary>Dùng lại kiểm tra danh tính thật của nhân viên đang hoạt động.</summary>
    private int XacDinhNhanVien(int maTaiKhoan)
    {
        int ma = khoDanhTinh.TimNhanVienTheoTaiKhoan(maTaiKhoan, "NHAN_VIEN");
        if (ma <= 0)
        {
            throw new UnauthorizedAccessException("Cần tài khoản nhân viên cửa hàng đang hoạt động.");
        }
        return ma;
    }

    /// <summary>Khóa đơn và đọc lại trạng thái trong cùng transaction cho mọi thao tác ghi.</summary>
    private void XuLyTrongGiaoDich(int maTaiKhoan, int maDon, Action<DonHang, int> thaoTac)
    {
        int maNhanVien = XacDinhNhanVien(maTaiKhoan);
        giaoDich.ThucHien(() =>
        {
            khoDon.KhoaXuLyDon(maDon);
            var don = lopDon.TimTheoMaId(maDon) ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng.");
            thaoTac(don, maNhanVien);
            return true;
        });
    }

    /// <summary>Đọc/khóa hồ sơ trước tài khoản, đồng nhất thứ tự với UC-11.</summary>
    private void KiemTraNguoiGiao(int maNguoi)
    {
        var nhanVien = lopNhanVien.TimTheoMa(maNguoi) ?? throw new ArgumentException("Không tìm thấy người giao.");
        bool dangHoatDong = nhanVien.KiemTraDangHoatDong();
        var taiKhoan = lopTaiKhoan.TimTheoMa(nhanVien.MaTaiKhoan);
        if (!dangHoatDong || nhanVien.LoaiNhanVien != "GIAO_HANG" || taiKhoan?.VaiTro != "GIAO_HANG" || !taiKhoan.KiemTraHoatDong())
        {
            throw new InvalidOperationException("Người giao đã ngừng hoạt động, bị khóa hoặc đổi vai trò. Vui lòng tải lại.");
        }
    }

    /// <summary>Không cho xử lý đơn thiếu chi tiết, tránh đổi trạng thái mà bỏ qua tồn.</summary>
    private List<ChiTietDon> LayChiTietBatBuoc(int maDon)
    {
        var cacMuc = lopChiTiet.LayTheoDon(maDon);
        if (cacMuc.Count == 0)
        {
            throw new InvalidOperationException("Đơn không có chi tiết hợp lệ.");
        }
        return cacMuc;
    }

    /// <summary>Đọc hết tồn trước khi ghi, hoàn theo thứ tự mã để tránh giữ khóa ngược nhau.</summary>
    private void HoanLuongGiu(List<ChiTietDon> cacMuc)
    {
        var cacTon = khoTon.LayTheoCacBanh(cacMuc.Select(muc => muc.MaBanh).ToList());
        foreach (var muc in cacMuc.OrderBy(muc => muc.MaBanh))
        {
            if (!cacTon.TryGetValue(muc.MaBanh, out var ton))
            {
                throw new InvalidOperationException("Thiếu dữ liệu tồn.");
            }
            ton.HoanSoLuong(muc.SoLuongDat);
        }
    }

    /// <summary>Mọi loại bánh phải được kiểm kê đúng một lần, số hư không vượt số đã đặt.</summary>
    private static void KiemTraBanhTra(List<ChiTietDon> cacMuc, YeuCauXuLyGiaoThatBai yeuCau)
    {
        if (!yeuCau.DaNhanVaKiemTraBanh || yeuCau.CacLoaiBanh is null
            || yeuCau.CacLoaiBanh.Count != cacMuc.Count || yeuCau.CacLoaiBanh.Select(muc => muc.MaBanh).Distinct().Count() != cacMuc.Count)
        {
            throw new ArgumentException("Cần xác nhận đã nhận/kiểm tra và nhập đủ từng loại bánh trả về.");
        }
        foreach (var muc in cacMuc)
        {
            var kiemKe = yeuCau.CacLoaiBanh.SingleOrDefault(banh => banh.MaBanh == muc.MaBanh);
            if (kiemKe is null || kiemKe.SoLuongHu < 0 || kiemKe.SoLuongHu > muc.SoLuongDat)
            {
                throw new ArgumentException("Số bánh hư không hợp lệ hoặc có loại bánh ngoài đơn.");
            }
        }
    }

    /// <summary>Hoàn lượng giữ rồi loại phần hư; nhật ký và đơn cùng commit/rollback.</summary>
    private void XuLyTonTraVe(string maDon, List<ChiTietDon> cacMuc, YeuCauXuLyGiaoThatBai yeuCau, int maNhanVien)
    {
        var cacTon = khoTon.LayTheoCacBanh(cacMuc.Select(muc => muc.MaBanh).ToList());
        string lyDo = "Trả bánh đơn " + maDon + ": " + yeuCau.GhiChu.Trim();
        if (lyDo.Length > 255)
        {
            // Lý do đầy đủ vẫn được lưu ở lịch sử đơn.
            lyDo = lyDo[..255];
        }
        foreach (var muc in cacMuc.OrderBy(muc => muc.MaBanh))
        {
            if (!cacTon.TryGetValue(muc.MaBanh, out var ton))
            {
                throw new InvalidOperationException("Thiếu tồn bánh trả về.");
            }
            int soHu = yeuCau.CacLoaiBanh.Single(banh => banh.MaBanh == muc.MaBanh).SoLuongHu;
            ton.HoanSoLuong(muc.SoLuongDat);
            lopNhatKyTon.GhiBienDong(muc.MaBanh, "HOAN_GIU", muc.SoLuongDat, lyDo, maNhanVien);
            if (soHu > 0)
            {
                if (!ton.DieuChinhTon(-soHu))
                {
                    throw new InvalidOperationException("Không thể loại bánh hư khỏi tồn.");
                }
                lopNhatKyTon.GhiBienDong(muc.MaBanh, "DIEU_CHINH", -soHu, lyDo, maNhanVien);
            }
        }
    }

    /// <summary>Dùng lại DTO snapshot, không lấy lại tên/giá sản phẩm hiện tại.</summary>
    private static PhanHoiDonNhanVien TaoPhanHoi(DonHang don, List<ChiTietDon> cacMuc)
    {
        return new PhanHoiDonNhanVien
        {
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
                ThoiDiemTao = DateTime.SpecifyKind(don.ThoiDiemTao, DateTimeKind.Utc),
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
