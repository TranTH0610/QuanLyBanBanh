using System.Text.Json;
using LoViSong.Contracts.Requests.DungChung.UC10_DoiSoatCOD;
using LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;
using LoViSong.Domain;

namespace LoViSong.BLL.DungChung.UC10_DoiSoatCOD;

/// <summary>Tra cứu dùng chung theo sequence 3.37, không thay đổi dữ liệu tiền/đơn.</summary>
public sealed class DichVuTraCuuCOD
{
    private readonly PhieuThuCOD lopPhieu;
    private readonly DoiSoatCOD lopDoiSoat;
    private readonly IKhoDoiSoatCOD khoDoiSoat;
    private readonly IKhoNhatKyQuanTri khoNhatKy;

    /// <summary>Nhận lớp dùng chung và kho chiếu thông tin/nhật ký theo khoản COD.</summary>
    public DichVuTraCuuCOD(PhieuThuCOD phieu, DoiSoatCOD doiSoat, IKhoDoiSoatCOD kho, IKhoNhatKyQuanTri nhatKy)
    {
        lopPhieu = phieu;
        lopDoiSoat = doiSoat;
        khoDoiSoat = kho;
        khoNhatKy = nhatKy;
    }

    /// <summary>Đọc phiếu theo khoảng ngày trước, sau đó đọc đối soát từng phiếu theo sequence.</summary>
    public List<PhanHoiKhoanCOD> TraCuu(int maTaiKhoan, string vaiTro, YeuCauTraCuuCOD yeuCau)
    {
        XacDinhNhanVien(maTaiKhoan, vaiTro);
        DateTime tuNgay = yeuCau.TuNgay?.ToUniversalTime() ?? DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
        DateTime denNgay = yeuCau.DenNgay?.ToUniversalTime() ?? DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);
        string trangThai = yeuCau.TrangThai ?? "all";
        string tuKhoa = yeuCau.TuKhoa?.Trim() ?? string.Empty;
        if (tuKhoa.Length > 150 || trangThai is not ("all" or "pending" or "difference" or "received"))
        {
            throw new ArgumentException("Điều kiện tra cứu COD không hợp lệ.");
        }

        List<PhieuThuCOD> cacPhieu = lopPhieu.LayTheoKhoangNgay(tuNgay, denNgay);
        List<PhanHoiKhoanCOD> ketQua = new();
        foreach (PhieuThuCOD phieu in cacPhieu)
        {
            DoiSoatCOD? doiSoat = lopDoiSoat.TimTheoPhieu(phieu.MaPhieuThu);
            PhanHoiKhoanCOD khoan = TaoPhanHoi(phieu, doiSoat, false);
            bool dungTrangThai = trangThai == "all" || trangThai == "pending" && doiSoat is null
                || trangThai == "received" && doiSoat is not null
                || trangThai == "difference" && doiSoat is not null && (khoan.ChenhLech != 0 || khoan.KetQuaDoiSoat == "DANG_XU_LY");
            if (dungTrangThai && (khoan.MaDon + " " + khoan.NguoiGiao).Contains(tuKhoa, StringComparison.OrdinalIgnoreCase))
            {
                ketQua.Add(khoan);
            }
        }

        return ketQua;
    }

    /// <summary>Đọc một khoản COD hợp lệ và lịch sử kiểm tra chỉ khi vai trò Admin.</summary>
    public PhanHoiKhoanCOD XemChiTiet(int maTaiKhoan, string vaiTro, int maPhieuThu)
    {
        XacDinhNhanVien(maTaiKhoan, vaiTro);
        PhieuThuCOD phieu = lopPhieu.TimTheoMa(maPhieuThu)
            ?? throw new KeyNotFoundException("Không tìm thấy phiếu thu COD hợp lệ.");
        DoiSoatCOD? doiSoat = lopDoiSoat.TimTheoPhieu(maPhieuThu);
        return TaoPhanHoi(phieu, doiSoat, vaiTro == "ADMIN");
    }

    /// <summary>Xác định hồ sơ đúng vai trò, dùng lại cho hai dịch vụ ghi mà không nhân bản kiểm tra quyền.</summary>
    public int XacDinhNhanVien(int maTaiKhoan, string vaiTro)
    {
        int maNhanVien = khoDoiSoat.TimNhanVienTheoTaiKhoan(maTaiKhoan, vaiTro);
        if (maNhanVien <= 0)
        {
            throw new UnauthorizedAccessException("Tài khoản chưa có hồ sơ nhân viên đúng quyền và đang hoạt động.");
        }

        return maNhanVien;
    }

    /// <summary>Ánh xạ thông tin hiện tại, khôi phục người/thời điểm bàn giao gốc từ nhật ký đầu tiên.</summary>
    internal PhanHoiKhoanCOD TaoPhanHoi(PhieuThuCOD phieu, DoiSoatCOD? doiSoat, bool coLichSu)
    {
        var thongTin = khoDoiSoat.LayThongTinPhieu(phieu.MaPhieuThu)
            ?? throw new KeyNotFoundException("Thiếu thông tin khoản COD.");
        PhanHoiKhoanCOD ketQua = new()
        {
            MaPhieuThu = phieu.MaPhieuThu,
            MaDon = thongTin.MaDon,
            NguoiGiao = thongTin.NguoiGiao,
            ThoiDiemThu = phieu.ThoiDiemThu,
            SoTienDaThu = phieu.SoTienThu
        };
        if (doiSoat is null)
        {
            return ketQua;
        }

        ketQua.SoTienBanGiao = doiSoat.SoTienBanGiao;
        ketQua.ChenhLech = doiSoat.TinhChenhLech(phieu.SoTienThu);
        ketQua.KetQuaDoiSoat = doiSoat.KetQuaDoiSoat;
        ketQua.HuongXuLy = doiSoat.HuongXuLy;
        ketQua.ThoiDiemCapNhat = doiSoat.ThoiDiemDoiSoat;
        ketQua.NguoiNhanBanGiao = khoDoiSoat.LayTenNhanVien(doiSoat.MaNguoiDoiSoat);
        ketQua.ThoiDiemBanGiao = doiSoat.ThoiDiemDoiSoat;
        List<NhatKyQuanTri> lichSu = khoNhatKy.LayLichSuDoiSoat(doiSoat.MaDoiSoat);
        foreach (NhatKyQuanTri suKien in lichSu)
        {
            try
            {
                using JsonDocument noiDung = JsonDocument.Parse(suKien.NoiDungThayDoi ?? "{}");
                JsonElement goc = noiDung.RootElement;
                if (suKien.MaNhatKy == lichSu[0].MaNhatKy)
                {
                    ketQua.NguoiNhanBanGiao = goc.GetProperty("NguoiNhanBanGiao").GetString();
                    ketQua.ThoiDiemBanGiao = goc.GetProperty("ThoiDiemBanGiao").GetDateTime();
                }
                string nguoiKiemTra = goc.GetProperty("NguoiKiemTra").GetString() ?? "Quản lý";
                ketQua.NguoiKiemTra = nguoiKiemTra;
                if (coLichSu)
                {
                    JsonElement sau = goc.GetProperty("Sau");
                    ketQua.LichSu.Add(new PhanHoiLichSuDoiSoat
                    {
                        ThoiDiem = suKien.ThoiDiemTao,
                        NguoiKiemTra = nguoiKiemTra,
                        KetQua = sau.GetProperty("KetQuaDoiSoat").GetString() ?? string.Empty,
                        HuongXuLy = sau.GetProperty("HuongXuLy").GetString()
                    });
                }
            }
            catch (Exception loi) when (loi is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                // Nhật ký cũ sai định dạng không được làm sai tiền hoặc chặn tra cứu khoản COD hiện tại.
            }
        }

        return ketQua;
    }
}
