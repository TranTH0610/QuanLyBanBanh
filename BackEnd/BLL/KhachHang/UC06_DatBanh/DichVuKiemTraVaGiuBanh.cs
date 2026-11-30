using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Domain;

namespace LoViSong.BLL.KhachHang.UC06_DatBanh;

/// <summary>Control UC-06.1: kiểm tra toàn bộ trước khi giữ bất kỳ bánh nào.</summary>
public sealed class DichVuKiemTraVaGiuBanh
{
    private readonly Banh lopBanh;
    private readonly DanhMucBanh lopDanhMuc;
    private readonly IKhoTonBanh khoTon;
    private readonly IKhoDonHang khoDon;

    /// <summary>Nhận các lớp dùng chung; kho đơn cung cấp khóa cùng transaction của UC-06.</summary>
    public DichVuKiemTraVaGiuBanh(Banh banh, DanhMucBanh danhMuc, IKhoTonBanh ton, IKhoDonHang don)
    {
        lopBanh = banh;
        lopDanhMuc = danhMuc;
        khoTon = ton;
        khoDon = don;
    }

    /// <summary>Đọc giá hiện hành và khả dụng để xem trước, không khóa ghi hoặc giữ tồn.</summary>
    public List<PhanHoiMucDatBanh> XemTruoc(List<MucGioHang> cacMuc)
    {
        return DocTatCa(cacMuc, false).Select(muc => muc.ThongTin).ToList();
    }

    /// <summary>Đọc/kiểm tra mọi bánh theo sequence, xác nhận giá rồi mới gọi GiuSoLuong trong cùng giao dịch.</summary>
    public List<PhanHoiMucDatBanh> KiemTraVaGiu(List<MucGioHang> cacMuc, string dauVet, decimal phiGiaoHang)
    {
        List<MucDaKiemTra> daKiemTra = DocTatCa(cacMuc, true);
        List<PhanHoiMucDatBanh> thongTin = daKiemTra.Select(muc => muc.ThongTin).ToList();
        if (ThongTinXacNhanDatBanh.TinhDauVet(thongTin, phiGiaoHang) != dauVet)
        {
            throw new InvalidOperationException("Giỏ hoặc giá bánh đã thay đổi. Vui lòng xem lại trước khi xác nhận.");
        }

        foreach (MucDaKiemTra muc in daKiemTra)
        {
            if (!muc.Ton.GiuSoLuong(muc.ThongTin.SoLuong))
            {
                throw new InvalidOperationException("Bánh vừa hết số lượng. Vui lòng điều chỉnh giỏ.");
            }
        }

        return thongTin;
    }

    /// <summary>Khóa theo mã tăng dần khi đặt thật; chỉ đọc/tính khả dụng ở lượt đầu, chưa cập nhật tồn.</summary>
    private List<MucDaKiemTra> DocTatCa(List<MucGioHang> cacMuc, bool khoa)
    {
        List<MucDaKiemTra> ketQua = new();
        foreach (MucGioHang muc in cacMuc.OrderBy(muc => muc.MaBanh))
        {
            if (khoa)
            {
                khoDon.KhoaBanh(muc.MaBanh);
            }

            Banh? banh = lopBanh.TimTheoMa(muc.MaBanh);
            if (banh is null || banh.TrangThaiBan != "DANG_BAN")
            {
                throw new InvalidOperationException("Có bánh đã ngừng bán hoặc hết hàng. Vui lòng điều chỉnh giỏ.");
            }

            DanhMucBanh? danhMuc = lopDanhMuc.TimTheoMa(banh.MaDanhMuc);
            Dictionary<int, TonBanh> cacTon = khoTon.LayTheoCacBanh(new List<int> { muc.MaBanh });
            cacTon.TryGetValue(muc.MaBanh, out TonBanh? ton);
            int khaDung = ton?.TinhSoKhaDung() ?? 0;
            if (muc.SoLuong <= 0 || muc.SoLuong > khaDung || danhMuc?.TrangThai != "ACTIVE")
            {
                throw new InvalidOperationException("Số lượng bánh khả dụng không đủ. Vui lòng điều chỉnh giỏ.");
            }

            decimal thanhTien = banh.DonGiaHienHanh * muc.SoLuong;
            if (thanhTien > 999999999999.99m)
            {
                throw new InvalidOperationException("Thành tiền vượt giới hạn cho phép.");
            }

            ketQua.Add(new MucDaKiemTra(ton!, new PhanHoiMucDatBanh
            {
                MaBanh = banh.MaBanh,
                TenBanh = banh.TenBanh,
                DuongDanHinhAnh = banh.DuongDanHinhAnh,
                DonGia = banh.DonGiaHienHanh,
                SoLuong = muc.SoLuong,
                ThanhTien = thanhTien
            }));
        }

        return ketQua;
    }

    /// <summary>Quan hệ kỹ thuật của một dòng vừa đọc và đối tượng tồn tương ứng.</summary>
    private sealed record MucDaKiemTra(TonBanh Ton, PhanHoiMucDatBanh ThongTin);
}
