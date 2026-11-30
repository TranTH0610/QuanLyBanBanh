using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Điều phối UC-03 bằng lớp KhachHang dùng lại và lớp DiaChiGiao theo sơ đồ.</summary>
public sealed class DichVuThongTinCaNhan
{
    private readonly HoSoKhachHang _khachHang;
    private readonly DiaChiGiao _diaChi;
    private readonly IGiaoDichDuLieu _giaoDich;

    /// <summary>Nhận các lớp nghiệp vụ dùng chung và giao dịch của yêu cầu.</summary>
    public DichVuThongTinCaNhan(HoSoKhachHang khachHang, DiaChiGiao diaChi, IGiaoDichDuLieu giaoDich)
    {
        _khachHang = khachHang;
        _diaChi = diaChi;
        _giaoDich = giaoDich;
    }

    /// <summary>Đọc hồ sơ đúng tài khoản trong phiên và danh sách địa chỉ thuộc hồ sơ đó.</summary>
    public KetQuaThongTinCaNhan XemThongTin(int maTaiKhoan)
    {
        HoSoKhachHang? hoSo = _khachHang.TimTheoTaiKhoan(maTaiKhoan);
        if (hoSo is null)
        {
            return new KetQuaThongTinCaNhan(TrangThaiThongTinCaNhan.KhongTimThay);
        }

        if (hoSo.TrangThai != "NORMAL")
        {
            return new KetQuaThongTinCaNhan(TrangThaiThongTinCaNhan.KhongDuocPhep);
        }

        return new KetQuaThongTinCaNhan(
            TrangThaiThongTinCaNhan.ThanhCong, hoSo, _diaChi.LayTheoKhach(hoSo.MaKhachHang));
    }

    /// <summary>UC-03.2: đọc hồ sơ/địa chỉ, xác minh quyền rồi lưu liên hệ trước địa chỉ trong cùng giao dịch.</summary>
    public KetQuaThongTinCaNhan CapNhatHoSo(int maTaiKhoan, string hoTen, string soDienThoai, string? email,
        int? maDiaChi = null, string? nguoiNhan = null, string? soDienThoaiNhan = null,
        string? diaChiDayDu = null, bool datLamMacDinh = false)
    {
        KetQuaThongTinCaNhan ketQua = XemThongTin(maTaiKhoan);
        if (ketQua.TrangThai != TrangThaiThongTinCaNhan.ThanhCong)
        {
            return ketQua;
        }

        DiaChiGiao? diaChi = maDiaChi.HasValue
            ? ketQua.CacDiaChi!.Find(muc => muc.MaDiaChi == maDiaChi.Value)
            : ketQua.CacDiaChi!.FirstOrDefault(muc => muc.LaMacDinh) ?? ketQua.CacDiaChi!.FirstOrDefault();
        if (maDiaChi.HasValue && diaChi is null)
        {
            return new KetQuaThongTinCaNhan(TrangThaiThongTinCaNhan.KhongTimThay);
        }

        _giaoDich.ThucHien(() =>
        {
            ketQua.HoSo!.CapNhatLienHe(hoTen.Trim(), soDienThoai, email);
            if (diaChi is not null)
            {
                diaChi.CapNhatDiaChi(
                    (nguoiNhan ?? diaChi.NguoiNhan).Trim(), soDienThoaiNhan ?? diaChi.SoDienThoaiNhan,
                    (diaChiDayDu ?? diaChi.DiaChiDayDu).Trim());
                if (datLamMacDinh)
                {
                    diaChi.DatLamMacDinh();
                }
            }

            return true;
        });
        return XemThongTin(maTaiKhoan);
    }

    /// <summary>Thêm địa chỉ theo phần mở rộng đã được chấp thuận; địa chỉ đầu tiên được đặt mặc định.</summary>
    public KetQuaThongTinCaNhan ThemDiaChi(
        int maTaiKhoan, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu, bool datLamMacDinh)
    {
        KetQuaThongTinCaNhan ketQua = XemThongTin(maTaiKhoan);
        if (ketQua.TrangThai != TrangThaiThongTinCaNhan.ThanhCong)
        {
            return ketQua;
        }

        _giaoDich.ThucHien(() =>
        {
            DiaChiGiao diaChiMoi = _diaChi.TaoDiaChi(
                ketQua.HoSo!.MaKhachHang, nguoiNhan.Trim(), soDienThoaiNhan, diaChiDayDu.Trim());
            if (datLamMacDinh || ketQua.CacDiaChi!.Count == 0)
            {
                diaChiMoi.DatLamMacDinh();
            }

            return true;
        });
        return XemThongTin(maTaiKhoan);
    }

    /// <summary>Giữ tương thích đường dẫn sửa địa chỉ cũ; dùng chung luồng lưu liên hệ rồi địa chỉ của UC-03.2.</summary>
    public KetQuaThongTinCaNhan CapNhatDiaChi(
        int maTaiKhoan, int maDiaChi, string nguoiNhan,
        string soDienThoaiNhan, string diaChiDayDu, bool datLamMacDinh)
    {
        KetQuaThongTinCaNhan ketQua = XemThongTin(maTaiKhoan);
        if (ketQua.TrangThai != TrangThaiThongTinCaNhan.ThanhCong)
        {
            return ketQua;
        }

        return CapNhatHoSo(maTaiKhoan, ketQua.HoSo!.HoTen, ketQua.HoSo.SoDienThoai, ketQua.HoSo.Email,
            maDiaChi, nguoiNhan, soDienThoaiNhan, diaChiDayDu, datLamMacDinh);
    }
}
