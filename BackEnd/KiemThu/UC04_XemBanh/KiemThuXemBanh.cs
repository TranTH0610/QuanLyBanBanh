using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.KiemThu.DungChung;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.UC04_XemBanh;

/// <summary>Chỉ kiểm tra danh sách và chi tiết bánh UC-04 với dữ liệu tạm, không chạy các UC mua hàng.</summary>
public static class KiemThuXemBanh
{
    private static int soTruongHopDat;

    /// <summary>Chọn kiểm tra API hoặc Web, mở API riêng và luôn dọn các dòng thử.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuKiemThuBanh duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        try
        {
            await mayChu.KhoiDongAsync();
            PhanHoiDanhSachBanh banDau = (await GuiAsync<PhanHoiDanhSachBanh>(
                mayChu.KhachHttp, "/api/banh", HttpStatusCode.OK))!;
            Console.WriteLine($"Số bánh công khai trước khi tạo dữ liệu thử: {banDau.CacBanh.Count}.");
            duLieu.TaoDuLieu();
            if (thamSo.Contains("--web"))
            {
                await KiemTraWebAsync(mayChu.DiaChiApi, duLieu);
            }
            else
            {
                await KiemTraApiAsync(mayChu.KhachHttp, duLieu);
                Console.WriteLine($"ĐẠT: {soTruongHopDat} trường hợp API UC-04.");
            }

            BaoDam(duLieu.TonKhongThayDoi(), "Xem bánh không được thay đổi lượng tồn hoặc thời điểm cập nhật.");
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " +
                (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            return 1;
        }
        finally
        {
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Gọi GET không kèm đăng nhập, kiểm tra phản hồi và không cache tình trạng tồn.</summary>
    private static async Task<T?> GuiAsync<T>(HttpClient mayKhach, string duongDan, HttpStatusCode maMongDoi)
        where T : class
    {
        using HttpResponseMessage phanHoi = await mayKhach.GetAsync(duongDan);
        BaoDam(phanHoi.StatusCode == maMongDoi,
            $"UC-04 mong đợi HTTP {(int)maMongDoi}, nhận {(int)phanHoi.StatusCode}.");
        soTruongHopDat++;
        if (phanHoi.StatusCode != HttpStatusCode.OK)
        {
            return null;
        }

        BaoDam(phanHoi.Headers.CacheControl?.NoStore == true, "Danh sách và chi tiết không được cache tồn cũ.");
        string noiDung = await phanHoi.Content.ReadAsStringAsync();
        BaoDam(!noiDung.Contains("soLuongDangGiu", StringComparison.OrdinalIgnoreCase)
            && !noiDung.Contains("soLuongHienCo", StringComparison.OrdinalIgnoreCase),
            "Chỉ công khai số khả dụng, không trả số tồn và lượng giữ nội bộ.");
        return await phanHoi.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>Kiểm tra công khai đúng trạng thái, số khả dụng, giá/mô tả/ảnh và đầu vào không hợp lệ.</summary>
    private static async Task KiemTraApiAsync(HttpClient mayKhach, DuLieuKiemThuBanh duLieu)
    {
        Dictionary<string, int> cacMa = duLieu.CacMaBanh;
        PhanHoiDanhSachBanh danhSach = (await GuiAsync<PhanHoiDanhSachBanh>(
            mayKhach, "/api/banh", HttpStatusCode.OK))!;
        int[] cacMaCongKhai =
        [
            cacMa["conHang"], cacMa["hetLuong"], cacMa["hetTrangThai"],
            cacMa["chuaCoTon"], cacMa["anhHong"], cacMa["anhSaiGiaoThuc"]
        ];
        BaoDam(cacMaCongKhai.All(ma => danhSach.CacBanh.Any(banh => banh.MaBanh == ma)),
            "Danh sách phải gồm bánh đang bán và hết hàng, kể cả chưa có ảnh hoặc dòng tồn.");
        BaoDam(!danhSach.CacBanh.Any(banh => banh.MaBanh == cacMa["tamNgung"]
            || banh.MaBanh == cacMa["danhMucNgung"]), "Không công khai bánh hoặc danh mục đã ngừng.");
        BaoDam(danhSach.CacDanhMuc.Any(muc => muc.TenDanhMuc == duLieu.TenDanhMuc)
            && !danhSach.CacDanhMuc.Any(muc => muc.TenDanhMuc == duLieu.TienTo + " Danh mục ngừng"),
            "Danh mục phải được đọc từ database và chỉ gồm danh mục hoạt động.");

        foreach (int ma in cacMaCongKhai)
        {
            PhanHoiBanh chiTiet = (await GuiAsync<PhanHoiBanh>(
                mayKhach, "/api/banh/" + ma, HttpStatusCode.OK))!;
            PhanHoiBanh trongDanhSach = danhSach.CacBanh.Single(banh => banh.MaBanh == ma);
            BaoDam(chiTiet.SoLuongKhaDung == trongDanhSach.SoLuongKhaDung
                && chiTiet.CoTheDat == trongDanhSach.CoTheDat,
                "Danh sách và chi tiết phải dùng cùng phép tính khả dụng và trạng thái đặt.");
        }

        PhanHoiBanh conHang = danhSach.CacBanh.Single(banh => banh.MaBanh == cacMa["conHang"]);
        BaoDam(conHang.SoLuongKhaDung == 5 && conHang.CoTheDat
            && conHang.TenBanh == duLieu.TenBanhConHang && conHang.DonGiaHienHanh == 395123.45m
            && conHang.DuongDanHinhAnh == "/Web/Assets/images/strawberry.jpg"
            && conHang.MoTa == "Mô tả thật <script>window.maDoc=1</script>",
            "Phải đọc đúng tên, ảnh, mô tả, giá decimal và lượng 8 trừ 3 bằng 5.");
        PhanHoiBanh hetLuong = danhSach.CacBanh.Single(banh => banh.MaBanh == cacMa["hetLuong"]);
        PhanHoiBanh hetTrangThai = danhSach.CacBanh.Single(banh => banh.MaBanh == cacMa["hetTrangThai"]);
        PhanHoiBanh chuaCoTon = danhSach.CacBanh.Single(banh => banh.MaBanh == cacMa["chuaCoTon"]);
        BaoDam(hetLuong.SoLuongKhaDung == 0 && !hetLuong.CoTheDat,
            "Bánh đã giữ hết lượng hiện có không được đặt.");
        BaoDam(hetTrangThai.SoLuongKhaDung == 8 && !hetTrangThai.CoTheDat,
            "Trạng thái HET_HANG phải chặn đặt kể cả khi dòng tồn còn dương.");
        BaoDam(chuaCoTon.SoLuongKhaDung == 0 && !chuaCoTon.CoTheDat
            && chuaCoTon.MoTa is null && chuaCoTon.DuongDanHinhAnh is null,
            "Không suy diễn còn hàng khi thiếu dòng tồn; giữ được các cột nullable.");

        foreach (string truongHop in new[] { "tamNgung", "danhMucNgung" })
        {
            await GuiAsync<PhanHoiBanh>(mayKhach, "/api/banh/" + cacMa[truongHop], HttpStatusCode.NotFound);
        }

        foreach (string maSai in new[] { "0", "-1", "khong_phai_so", "2147483648", "1%20OR%201%3D1" })
        {
            await GuiAsync<PhanHoiBanh>(mayKhach, "/api/banh/" + maSai, HttpStatusCode.BadRequest);
        }

        await GuiAsync<PhanHoiBanh>(mayKhach, "/api/banh/2147483647", HttpStatusCode.NotFound);
        duLieu.DoiTrangThaiBanh("conHang", "TAM_NGUNG");
        await GuiAsync<PhanHoiBanh>(mayKhach, "/api/banh/" + cacMa["conHang"], HttpStatusCode.NotFound);
        PhanHoiDanhSachBanh daNgung = (await GuiAsync<PhanHoiDanhSachBanh>(
            mayKhach, "/api/banh", HttpStatusCode.OK))!;
        BaoDam(!daNgung.CacBanh.Any(banh => banh.MaBanh == cacMa["conHang"]),
            "API phải đọc trạng thái mới, không trả bánh tạm ngừng từ cache.");
    }

    /// <summary>Chỉ kiểm tra Web UC-04, truyền mã sản phẩm thử qua môi trường, không tạo dữ liệu thường trực.</summary>
    private static async Task KiemTraWebAsync(Uri diaChiApi, DuLieuKiemThuBanh duLieu)
    {
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC04_XemBanh/KiemTraXemBanh.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = diaChiApi.ToString();
        thongTin.Environment["LOVISONG_KIEM_THU_CAC_BANH"] = JsonSerializer.Serialize(duLieu.CacMaBanh);
        thongTin.Environment["LOVISONG_KIEM_THU_TEN_BANH"] = duLieu.TenBanhConHang;
        thongTin.Environment["LOVISONG_KIEM_THU_TEN_DANH_MUC"] = duLieu.TenDanhMuc;
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra giao diện UC-04 không đạt.");
    }

    /// <summary>Dừng đúng trường hợp đang kiểm tra với thông báo không chứa bí mật kết nối.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
