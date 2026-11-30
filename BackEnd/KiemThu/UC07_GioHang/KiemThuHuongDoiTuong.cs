using LoViSong.Domain;

namespace LoViSong.KiemThu.UC07_GioHang;

/// <summary>Kiểm tra hành vi Domain bằng kho chỉ lưu/đọc, không có SQL hoặc thuật toán cộng số lượng.</summary>
internal static class KiemThuHuongDoiTuong
{
    private static int soTruongHopDat;

    /// <summary>Chứng minh quy tắc chạy ngay trong lớp dù không có BLL hoặc database.</summary>
    public static int Chay()
    {
        try
        {
            KiemTra("Lần thêm đầu", kho =>
            {
                GioHang gio = kho.TaoGio();
                gio.ThemBanh(1, 2, 12.5m);
                BaoDam(gio.MaGioHang == 10 && kho.CacMuc.Single().SoLuong == 2);
            });
            KiemTra("Cộng số lượng trong Domain", kho =>
            {
                GioHang gio = kho.TaoGio();
                gio.ThemBanh(1, 2, 12.5m);
                gio.ThemBanh(1, 1, 15m);
                BaoDam(kho.CacMuc.Single().SoLuong == 3 && kho.CacMuc.Single().DonGiaTamTinh == 15m);
            });
            KiemTra("Tổng từ nhiều mục", kho =>
            {
                GioHang gio = kho.TaoGio();
                gio.ThemBanh(1, 2, 12.5m);
                gio.ThemBanh(2, 1, 7.25m);
                BaoDam(gio.TinhTongTienTamTinh() == 32.25m);
            });
            KiemTra("Số lượng không dương", kho =>
            {
                MongDoiLoi<ArgumentException>(() => kho.TaoGio().ThemBanh(1, 0, 12.5m));
                BaoDam(kho.SoLanGhi == 0);
            });
            KiemTra("Đơn giá không dương", kho =>
            {
                MongDoiLoi<ArgumentException>(() => kho.TaoGio().ThemBanh(1, 1, 0));
                BaoDam(kho.SoLanGhi == 0);
            });
            KiemTra("Tổng số lượng vượt tồn", kho =>
            {
                GioHang gio = kho.TaoGio();
                gio.ThemBanh(1, 3, 12.5m);
                MongDoiLoi<InvalidOperationException>(() => gio.ThemBanh(1, 3, 12.5m));
                BaoDam(kho.SoLanGhi == 1 && kho.CacMuc.Single().SoLuong == 3);
            });
            KiemTra("Không tràn INT", kho =>
            {
                MucGioHang muc = kho.TaoMuc(1, int.MaxValue, 1);
                kho.CacMuc.Add(muc);
                MongDoiLoi<InvalidOperationException>(() => kho.TaoGio(10).ThemBanh(1, 1, 1));
                BaoDam(kho.SoLanGhi == 0 && muc.SoLuong == int.MaxValue);
            });
            KiemTra("Bánh ngừng bán", kho =>
            {
                kho.TrangThaiBanh = "TAM_NGUNG";
                MongDoiLoi<InvalidOperationException>(() => kho.TaoGio().ThemBanh(1, 1, 1));
                BaoDam(kho.SoLanGhi == 0);
            });
            KiemTra("Danh mục ngừng", kho =>
            {
                kho.TrangThaiDanhMuc = "INACTIVE";
                MongDoiLoi<InvalidOperationException>(() => kho.TaoGio().ThemBanh(1, 1, 1));
                BaoDam(kho.SoLanGhi == 0);
            });
            KiemTra("Thiếu dòng tồn", kho =>
            {
                kho.CoTonBanh = false;
                MongDoiLoi<InvalidOperationException>(() => kho.TaoGio().ThemBanh(1, 1, 1));
                BaoDam(kho.SoLanGhi == 0);
            });
            KiemTra("Sửa số lượng", kho =>
            {
                MucGioHang muc = kho.TaoMuc(1, 2, 12.5m);
                kho.CacMuc.Add(muc);
                muc.CapNhatSoLuong(4);
                BaoDam(muc.SoLuong == 4 && muc.TinhTienDong() == 50m && kho.SoLanGhi == 1);
            });
            KiemTra("Sửa quá tồn giữ thuộc tính cũ", kho =>
            {
                MucGioHang muc = kho.TaoMuc(1, 2, 12.5m);
                MongDoiLoi<InvalidOperationException>(() => muc.CapNhatSoLuong(6));
                BaoDam(muc.SoLuong == 2 && kho.SoLanGhi == 0);
            });
            KiemTra("Lưu lỗi giữ số lượng cũ", kho =>
            {
                MucGioHang muc = kho.TaoMuc(1, 2, 12.5m);
                kho.LoiKhiGhi = true;
                MongDoiLoi<InvalidOperationException>(() => muc.CapNhatSoLuong(3));
                BaoDam(muc.SoLuong == 2);
            });
            KiemTra("Thêm lỗi không sửa mục đã đọc", kho =>
            {
                MucGioHang muc = kho.TaoMuc(1, 2, 12.5m);
                kho.CacMuc.Add(muc);
                GioHang gio = kho.TaoGio(10);
                BaoDam(gio.TinhTongTienTamTinh() == 25m);
                kho.LoiKhiGhi = true;
                MongDoiLoi<InvalidOperationException>(() => gio.ThemBanh(1, 1, 15m));
                BaoDam(muc.SoLuong == 2 && gio.TinhTongTienTamTinh() == 25m);
            });
            KiemTra("Xóa mục không có", kho =>
            {
                MongDoiLoi<KeyNotFoundException>(() => kho.TaoGio(10).XoaBanh(1));
                BaoDam(kho.SoLanGhi == 0);
            });
            KiemTra("Xóa bánh đã ngừng", kho =>
            {
                kho.CacMuc.Add(kho.TaoMuc(1, 2, 12.5m));
                GioHang gio = kho.TaoGio(10);
                BaoDam(gio.TinhTongTienTamTinh() == 25m);
                kho.TrangThaiBanh = "TAM_NGUNG";
                gio.XoaBanh(1);
                BaoDam(gio.TinhTongTienTamTinh() == 0 && kho.CacMuc.Count == 0);
            });
            Console.WriteLine($"ĐẠT: {soTruongHopDat} trường hợp Domain không dùng database.");
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " + loi.Message);
            return 1;
        }
    }

    /// <summary>Tạo kho riêng mỗi trường hợp để các kiểm tra không phụ thuộc nhau.</summary>
    private static void KiemTra(string ten, Action<KhoGioGiaLap> thaoTac)
    {
        try
        {
            thaoTac(new KhoGioGiaLap());
            soTruongHopDat++;
        }
        catch (Exception loi)
        {
            throw new InvalidOperationException(ten + ": " + loi.Message);
        }
    }

    /// <summary>Xác nhận lớp Domain từ chối đúng loại lỗi.</summary>
    private static void MongDoiLoi<T>(Action thaoTac) where T : Exception
    {
        try
        {
            thaoTac();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException("Domain chưa từ chối dữ liệu không hợp lệ.");
    }

    /// <summary>Dừng khi trạng thái đối tượng hoặc số lần ghi không đúng kỳ vọng.</summary>
    private static void BaoDam(bool dieuKien)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException("Trạng thái đối tượng hoặc số lần ghi không đúng.");
        }
    }
}
