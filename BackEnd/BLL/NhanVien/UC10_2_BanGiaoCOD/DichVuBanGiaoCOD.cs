using LoViSong.BLL.DungChung.UC10_DoiSoatCOD;
using LoViSong.Domain;

namespace LoViSong.BLL.NhanVien.UC10_2_BanGiaoCOD;

/// <summary>Nhân viên ghi thực nhận theo sequence 3.38, không tạo thêm doanh thu.</summary>
public sealed class DichVuBanGiaoCOD
{
    private readonly DichVuTraCuuCOD traCuu;
    private readonly PhieuThuCOD lopPhieu;
    private readonly DoiSoatCOD lopDoiSoat;
    private readonly IKhoDoiSoatCOD kho;
    private readonly IGiaoDichDuLieu giaoDich;

    /// <summary>Nhận các lớp dùng chung cho phần bàn giao của nhân viên.</summary>
    public DichVuBanGiaoCOD(DichVuTraCuuCOD dichVuTraCuu, PhieuThuCOD phieu, DoiSoatCOD doiSoat,
        IKhoDoiSoatCOD khoDoiSoat, IGiaoDichDuLieu giaoDichDuLieu)
    {
        traCuu = dichVuTraCuu;
        lopPhieu = phieu;
        lopDoiSoat = doiSoat;
        kho = khoDoiSoat;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Tìm phiếu → tìm đối soát → ghi bàn giao → tính chênh lệch theo đúng sequence.</summary>
    public void GhiNhan(int maTaiKhoan, int maPhieuThu, decimal soTienBanGiao, bool daNhanTien)
    {
        if (!daNhanTien)
        {
            throw new ArgumentException("Cần xác nhận đã nhận và kiểm đếm tiền mặt thực tế.");
        }
        int maNhanVien = traCuu.XacDinhNhanVien(maTaiKhoan, "NHAN_VIEN");
        giaoDich.ThucHien(() =>
        {
            kho.KhoaTheoPhieu(maPhieuThu);
            PhieuThuCOD phieu = lopPhieu.TimTheoMa(maPhieuThu)
                ?? throw new KeyNotFoundException("Không tìm thấy phiếu thu COD hợp lệ.");
            DoiSoatCOD? daBanGiao = lopDoiSoat.TimTheoPhieu(maPhieuThu);
            if (daBanGiao is not null)
            {
                throw new InvalidOperationException("Khoản COD đã được bàn giao. Không được ghi nhận lần nữa.");
            }

            DoiSoatCOD doiSoat = lopDoiSoat.GhiNhanBanGiao(maPhieuThu, soTienBanGiao, maNhanVien);
            doiSoat.TinhChenhLech(phieu.SoTienThu);
            return true;
        });
    }
}
