using System.Text.Json;
using LoViSong.BLL.DungChung.UC10_DoiSoatCOD;
using LoViSong.Contracts.Requests.Admin.UC10_DoiSoatCOD;
using LoViSong.Domain;

namespace LoViSong.BLL.Admin.UC10_DoiSoatCOD;

/// <summary>Admin kiểm tra theo sequence 3.39; lưu nhật ký trước/sau và cập nhật cùng giao dịch.</summary>
public sealed class DichVuKiemTraCOD
{
    private readonly DichVuTraCuuCOD traCuu;
    private readonly PhieuThuCOD lopPhieu;
    private readonly DoiSoatCOD lopDoiSoat;
    private readonly NhatKyQuanTri lopNhatKy;
    private readonly IKhoDoiSoatCOD kho;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các lớp và kho kỹ thuật dùng chung.</summary>
    public DichVuKiemTraCOD(DichVuTraCuuCOD dichVuTraCuu, PhieuThuCOD phieu, DoiSoatCOD doiSoat,
        NhatKyQuanTri nhatKy, IKhoDoiSoatCOD khoDoiSoat, IGiaoDichDuLieu giaoDichDuLieu)
    {
        traCuu = dichVuTraCuu;
        lopPhieu = phieu;
        lopDoiSoat = doiSoat;
        lopNhatKy = nhatKy;
        kho = khoDoiSoat;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Tìm phiếu → tìm đối soát → tính chênh → cập nhật kết quả → ghi nhật ký, không thay tiền.</summary>
    public void KiemTra(int maTaiKhoan, int maPhieuThu, YeuCauKiemTraCOD yeuCau)
    {
        int maAdmin = traCuu.XacDinhNhanVien(maTaiKhoan, "ADMIN");
        giaoDich.ThucHien(() =>
        {
            kho.KhoaTheoPhieu(maPhieuThu);
            PhieuThuCOD phieu = lopPhieu.TimTheoMa(maPhieuThu)
                ?? throw new KeyNotFoundException("Không tìm thấy phiếu thu COD hợp lệ.");
            DoiSoatCOD doiSoat = lopDoiSoat.TimTheoPhieu(maPhieuThu)
                ?? throw new InvalidOperationException("Nhân viên chưa ghi nhận bàn giao tiền. Chưa thể kiểm tra đối soát.");
            doiSoat.TinhChenhLech(phieu.SoTienThu);
            if (yeuCau.ThoiDiemDaDoc?.UtcDateTime != doiSoat.ThoiDiemDoiSoat)
            {
                throw new InvalidOperationException("Khoản đối soát đã thay đổi. Vui lòng tải lại trước khi lưu.");
            }

            var truocKiemTra = traCuu.TaoPhanHoi(phieu, doiSoat, false);
            JsonElement truoc = JsonSerializer.SerializeToElement(doiSoat);
            doiSoat.CapNhatKetQua(yeuCau.KetQua, yeuCau.HuongXuLy ?? string.Empty, maAdmin);
            string noiDung = JsonSerializer.Serialize(new
            {
                Truoc = truoc,
                Sau = doiSoat,
                truocKiemTra.NguoiNhanBanGiao,
                truocKiemTra.ThoiDiemBanGiao,
                NguoiKiemTra = kho.LayTenNhanVien(maAdmin)
            });
            lopNhatKy.GhiNhatKy(maTaiKhoan, "KIEM_TRA_COD", "DOI_SOAT_COD", doiSoat.MaDoiSoat, noiDung);
            return true;
        });
    }
}
