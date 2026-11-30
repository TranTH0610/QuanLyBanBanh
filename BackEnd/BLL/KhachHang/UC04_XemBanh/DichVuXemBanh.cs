using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.Domain;

namespace LoViSong.BLL.KhachHang.UC04_XemBanh;

/// <summary>Điều phối hai UC xem bánh, dùng các lớp Banh, DanhMucBanh và TonBanh theo sơ đồ.</summary>
public sealed class DichVuXemBanh
{
    private readonly Banh lopBanh;
    private readonly DanhMucBanh lopDanhMuc;
    private readonly IKhoDanhMucBanh khoDanhMuc;
    private readonly IKhoTonBanh khoTonBanh;

    /// <summary>Nhận các lớp dùng chung và kho đọc theo lô để không truy vấn tồn lặp cho từng bánh.</summary>
    public DichVuXemBanh(
        Banh banh, DanhMucBanh danhMuc, IKhoDanhMucBanh khoLuuTruDanhMuc, IKhoTonBanh khoLuuTruTon)
    {
        lopBanh = banh;
        lopDanhMuc = danhMuc;
        khoDanhMuc = khoLuuTruDanhMuc;
        khoTonBanh = khoLuuTruTon;
    }

    /// <summary>Lấy bánh được công khai và tính số khả dụng, không giữ hoặc thay đổi tồn.</summary>
    public PhanHoiDanhSachBanh XemDanhSach()
    {
        return TaoDanhSach(lopBanh.LayDangBan());
    }

    /// <summary>Ghép danh mục và tồn theo lô cho kết quả UC-04/UC-05, dùng chung ánh xạ và cách tính khả dụng.</summary>
    internal PhanHoiDanhSachBanh TaoDanhSach(List<Banh> cacBanh,
        IReadOnlyDictionary<int, DanhMucBanh>? danhMucDaKiemTra = null)
    {
        List<DanhMucBanh> cacDanhMuc = khoDanhMuc.LayDangHoatDong();
        IReadOnlyDictionary<int, DanhMucBanh> danhMucTheoMa = danhMucDaKiemTra
            ?? cacDanhMuc.ToDictionary(danhMuc => danhMuc.MaDanhMuc);
        List<int> cacMaBanh = cacBanh.Select(banh => banh.MaBanh).ToList();
        Dictionary<int, TonBanh> tonTheoMa = khoTonBanh.LayTheoCacBanh(cacMaBanh);
        PhanHoiDanhSachBanh ketQua = new();

        foreach (DanhMucBanh danhMuc in cacDanhMuc)
        {
            ketQua.CacDanhMuc.Add(new PhanHoiDanhMucBanh
            {
                MaDanhMuc = danhMuc.MaDanhMuc,
                TenDanhMuc = danhMuc.TenDanhMuc
            });
        }

        foreach (Banh banh in cacBanh)
        {
            if (danhMucTheoMa.TryGetValue(banh.MaDanhMuc, out DanhMucBanh? danhMuc))
            {
                tonTheoMa.TryGetValue(banh.MaBanh, out TonBanh? tonBanh);
                ketQua.CacBanh.Add(TaoThongTinBanh(banh, danhMuc, tonBanh));
            }
        }

        return ketQua;
    }

    /// <summary>Chỉ trả chi tiết bánh còn công khai; bánh hết hàng vẫn xem được nhưng không thể đặt.</summary>
    public PhanHoiBanh? XemChiTiet(int maBanh)
    {
        Banh? banh = lopBanh.TimTheoMa(maBanh);
        if (banh is null || banh.TrangThaiBan == "TAM_NGUNG")
        {
            return null;
        }

        DanhMucBanh? danhMuc = lopDanhMuc.TimTheoMa(banh.MaDanhMuc);
        if (danhMuc is null || danhMuc.TrangThai != "ACTIVE")
        {
            return null;
        }

        Dictionary<int, TonBanh> tonTheoMa = khoTonBanh.LayTheoCacBanh([maBanh]);
        tonTheoMa.TryGetValue(maBanh, out TonBanh? tonBanh);
        return TaoThongTinBanh(banh, danhMuc, tonBanh);
    }

    /// <summary>Dùng cùng phép tính và quy tắc trạng thái cho danh sách lẫn chi tiết.</summary>
    private static PhanHoiBanh TaoThongTinBanh(Banh banh, DanhMucBanh danhMuc, TonBanh? tonBanh)
    {
        // Chưa có dòng tồn thì chưa xác định được bánh sẵn để bán, không suy diễn còn hàng.
        int soLuongKhaDung = 0;
        if (tonBanh is not null)
        {
            soLuongKhaDung = tonBanh.TinhSoKhaDung();
        }

        return new PhanHoiBanh
        {
            MaBanh = banh.MaBanh,
            MaDanhMuc = banh.MaDanhMuc,
            TenDanhMuc = danhMuc.TenDanhMuc,
            TenBanh = banh.TenBanh,
            DonGiaHienHanh = banh.DonGiaHienHanh,
            MoTa = banh.MoTa,
            DuongDanHinhAnh = banh.DuongDanHinhAnh,
            TrangThaiBan = banh.TrangThaiBan,
            SoLuongKhaDung = soLuongKhaDung,
            CoTheDat = banh.TrangThaiBan == "DANG_BAN" && soLuongKhaDung > 0
        };
    }
}
