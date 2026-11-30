using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC09_KetQuaGiaoHang;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.UC10_DoiSoatCOD;

/// <summary>Chỉ kiểm tra UC-10 và điểm nối phiếu thu UC-09, không chạy toàn bộ các UC.</summary>
internal static class KiemThuDoiSoat
{
    private static int soYeuCau;
    private static readonly Dictionary<string, PhanHoiDangNhap> cacPhien = new();

    /// <summary>Tạo dữ liệu riêng, mở API cổng riêng và luôn dọn theo thứ tự khóa ngoại.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuGiaoHang duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        try
        {
            if (thamSo.Contains("--bo-sung-admin"))
            {
                duLieu.Don.Sql(File.ReadAllText("Database/Scripts/05_BoSungHoSoAdmin.sql"));
                Console.WriteLine("Đã kiểm tra/bổ sung hồ sơ Admin, không thay mật khẩu.");
            }
            await mayChu.KhoiDongAsync();
            await duLieu.TaoAsync(mayChu.KhachHttp);
            await TaoTaiKhoanAsync(mayChu.KhachHttp, duLieu);
            if (thamSo.Contains("--web") || thamSo.Contains("--desktop"))
            {
                int maPhieu = await TaoPhieuAsync(mayChu.KhachHttp, duLieu);
                await KiemTraGiaoDienAsync(mayChu, duLieu, maPhieu, thamSo.Contains("--desktop"));
            }
            else
            {
                await KiemTraApiAsync(mayChu.KhachHttp, duLieu);
                await KiemTraThuTu.KiemTraAsync(mayChu, duLieu, cacPhien["nv"], cacPhien["ql"]);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-10; sequence và rollback SQL thật.");
            }
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            Console.Error.WriteLine(loi.StackTrace);
            return 1;
        }
        finally
        {
            foreach (string ten in new[] { "nv", "nv2", "ql", "ql2" })
            {
                duLieu.Don.Sql("""
                    DELETE FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id IN
                        (SELECT tai_khoan_id FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten);
                    DELETE FROM dbo.DOI_SOAT_COD WHERE phieu_thu_id IN
                        (SELECT p.phieu_thu_id FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
                         JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id JOIN dbo.KHACH_HANG k ON k.khach_hang_id=d.khach_hang_id
                         JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id WHERE a.ten_dang_nhap IN (@a,@b));
                    DELETE n FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id WHERE a.ten_dang_nhap=@ten;
                    DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten;
                    """, ("@ten", duLieu.Don.TienTo + ten), ("@a", duLieu.Don.TienTo + "a"), ("@b", duLieu.Don.TienTo + "b"));
            }
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Tạo nhân viên/Admin riêng và đăng nhập thật bằng mật khẩu ngẫu nhiên.</summary>
    private static async Task TaoTaiKhoanAsync(HttpClient http, DuLieuGiaoHang duLieu)
    {
        PasswordHasher<object> boBam = new();
        foreach (string ten in new[] { "nv", "nv2", "ql", "ql2" })
        {
            bool laAdmin = ten.StartsWith("ql");
            duLieu.Don.Sql("""
                INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
                    VALUES(@ten,@bam,@vai,N'ACTIVE',SYSUTCDATETIME());
                DECLARE @tk INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
                    VALUES(@tk,@ho,@loai,@sdt,N'ACTIVE');
                """, ("@ten", duLieu.Don.TienTo + ten), ("@bam", boBam.HashPassword(new object(), duLieu.Don.MatKhau)),
                ("@vai", laAdmin ? "ADMIN" : "NHAN_VIEN"), ("@loai", laAdmin ? "ADMIN" : "CUA_HANG"),
                ("@ho", "Kiểm tra " + ten), ("@sdt", "07" + Random.Shared.NextInt64(10000000, 99999999)));
            using var phanHoi = await http.PostAsJsonAsync("/api/dang-nhap", new { TenDangNhap = duLieu.Don.TienTo + ten, duLieu.Don.MatKhau });
            phanHoi.EnsureSuccessStatusCode();
            cacPhien.Add(ten, (await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!);
        }
    }

    /// <summary>UC-09 tạo phiếu thu hợp lệ để kiểm tra tích hợp UC-10.</summary>
    internal static async Task<int> TaoPhieuAsync(HttpClient http, DuLieuGiaoHang duLieu)
    {
        // Fixture UC-09 chỉ đủ một đơn; cấp thêm tồn cho hai bánh thử khi UC-10 cần nhiều phiếu.
        foreach (string tenBanh in new[] { "conHang", "anhHong" })
        {
            duLieu.Don.Sql("UPDATE dbo.TON_BANH SET so_luong_hien_co=so_luong_hien_co+10 WHERE banh_id=@banh",
                ("@banh", duLieu.Don.Banh.CacMaBanh[tenBanh]));
        }
        var (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        await Gui(http, "POST", $"/api/nguoi-giao-hang/lan-giao/{maLan}/thanh-cong", duLieu.CacPhien["a"],
            new { SoTienThu = don.TongCOD, DaGiaoVaThuTien = true }, 204);
        return (int)duLieu.Don.Sql("SELECT phieu_thu_id FROM dbo.PHIEU_THU_COD WHERE lan_giao_id=@lan", ("@lan", maLan))!;
    }

    /// <summary>Kiểm tra quyền, tiền lẻ, chênh lệch, chống trùng, nhật ký và phiên bản đồng thời.</summary>
    private static async Task KiemTraApiAsync(HttpClient http, DuLieuGiaoHang duLieu)
    {
        const string doc = "/api/doi-soat-cod";
        var nv = cacPhien["nv"];
        var ql = cacPhien["ql"];
        await Gui(http, "GET", doc, null, null, 401);
        await Gui(http, "GET", doc, duLieu.Don.CacPhien["a"], null, 403);
        await Gui(http, "GET", doc, duLieu.CacPhien["a"], null, 403);
        await Gui(http, "GET", doc + "?TuNgay=2027-01-01&DenNgay=2026-01-01", nv, null, 400);
        await Gui(http, "GET", doc + "?TrangThai=sai", nv, null, 400);
        var trong = await Gui(http, "GET", doc + "?TuKhoa=" + duLieu.Don.TienTo, nv);
        BaoDam(trong.GetArrayLength() == 0, "Tra cứu không khớp phải trả danh sách trống.");

        int maPhieu = await TaoPhieuAsync(http, duLieu);
        string nhan = "/api/nhan-vien/ban-giao-cod/" + maPhieu;
        string kiem = "/api/admin/doi-soat-cod/" + maPhieu;
        await Gui(http, "POST", nhan, ql, new { SoTienBanGiao = 0, DaNhanTien = true }, 403);
        await Gui(http, "PUT", kiem, nv, new { KetQua = "DU_TIEN", ThoiDiemDaDoc = DateTimeOffset.UtcNow }, 403);
        await Gui(http, "PUT", kiem, ql, new { KetQua = "DU_TIEN", ThoiDiemDaDoc = DateTimeOffset.UtcNow }, 409);
        await Gui(http, "GET", doc + "/2147483647", nv, null, 404);
        await Gui(http, "POST", nhan, nv, new { DaNhanTien = true }, 400);
        await Gui(http, "POST", nhan, nv, new { SoTienBanGiao = 0, DaNhanTien = false }, 400);
        foreach (decimal sai in new[] { -1m, 0.001m, 1000000000000m })
        {
            await Gui(http, "POST", nhan, nv, new { SoTienBanGiao = sai, DaNhanTien = true }, 400);
        }
        string dauVet = duLieu.DauVet();
        var truoc = await Doc(http, maPhieu, nv);
        decimal thucNhan = truoc.SoTienDaThu - 0.25m;
        await Gui(http, "POST", nhan, nv, new { SoTienBanGiao = thucNhan, DaNhanTien = true, MaNguoiDoiSoat = -1 }, 204);
        var sau = await Doc(http, maPhieu, ql);
        BaoDam(sau.ChenhLech == -0.25m && sau.KetQuaDoiSoat == "THIEU_TIEN" && sau.NguoiNhanBanGiao == "Kiểm tra nv", "Bàn giao thiếu phải giữ tiền lẻ và lấy người nhận từ phiên.");
        await Gui(http, "POST", nhan, cacPhien["nv2"], new { SoTienBanGiao = truoc.SoTienDaThu, DaNhanTien = true }, 409);
        await Gui(http, "PUT", kiem, ql, new { KetQua = "THIEU_TIEN", HuongXuLy = "", ThoiDiemDaDoc = sau.ThoiDiemCapNhat }, 400);
        await Gui(http, "PUT", kiem, ql, new { KetQua = "DU_TIEN", HuongXuLy = "Sai kết quả", ThoiDiemDaDoc = sau.ThoiDiemCapNhat }, 400);
        await Gui(http, "PUT", kiem, ql, new { KetQua = "DANG_XU_LY", HuongXuLy = "Đang xác minh <script>window.maDoc=1</script>",
            ThoiDiemDaDoc = sau.ThoiDiemCapNhat, SoTienBanGiao = 1, SoTienDaThu = 1 }, 204);
        await Gui(http, "PUT", kiem, ql, new { KetQua = "THIEU_TIEN", HuongXuLy = "Phiên bản cũ", ThoiDiemDaDoc = sau.ThoiDiemCapNhat }, 409);
        var dangXuLy = await Doc(http, maPhieu, ql);
        BaoDam(dangXuLy.LichSu.Count == 1 && dangXuLy.NguoiNhanBanGiao == sau.NguoiNhanBanGiao
            && dangXuLy.ThoiDiemBanGiao == sau.ThoiDiemBanGiao && dangXuLy.SoTienBanGiao == thucNhan, "Nhật ký phải giữ người nhận/thời điểm/tiền ban đầu.");
        var haiLan = await Task.WhenAll(
            Gui(http, "PUT", kiem, ql, new { KetQua = "THIEU_TIEN", HuongXuLy = "Đã xác minh", ThoiDiemDaDoc = dangXuLy.ThoiDiemCapNhat }, null),
            Gui(http, "PUT", kiem, cacPhien["ql2"], new { KetQua = "DANG_XU_LY", HuongXuLy = "Xác minh tiếp", ThoiDiemDaDoc = dangXuLy.ThoiDiemCapNhat }, null));
        BaoDam(haiLan.Select(p => p.GetInt32()).Order().SequenceEqual(new[] { 204, 409 }), "Hai Admin cùng phiên bản chỉ một người lưu thành công.");
        var cuoi = await Doc(http, maPhieu, ql);
        BaoDam(cuoi.LichSu.Count == 2 && cuoi.NguoiNhanBanGiao == sau.NguoiNhanBanGiao && cuoi.ThoiDiemBanGiao == sau.ThoiDiemBanGiao,
            "Hai lần kiểm tra không được ghi đè lịch sử nhận tiền.");
        BaoDam(dauVet == duLieu.DauVet(), "UC-10 không được thay đơn, tiền thu, lần giao, tồn hoặc lịch sử đơn.");
        var khop = await Gui(http, "GET", doc + "?TuKhoa=" + Uri.EscapeDataString(cuoi.MaDon) + "&TrangThai=difference", nv);
        BaoDam(khop.GetArrayLength() == 1, "Lọc mã đơn và chênh lệch phải trả đúng phiếu.");
        var nvDoc = await Doc(http, maPhieu, nv);
        BaoDam(nvDoc.LichSu.Count == 0, "Nhân viên không nhận lịch sử quản trị.");

        foreach (decimal lech in new[] { 0m, 0.5m })
        {
            int phieuMoi = await TaoPhieuAsync(http, duLieu);
            var khoan = await Doc(http, phieuMoi, nv);
            var ketQua = await Task.WhenAll(
                Gui(http, "POST", "/api/nhan-vien/ban-giao-cod/" + phieuMoi, nv, new { SoTienBanGiao = khoan.SoTienDaThu + lech, DaNhanTien = true }, null),
                Gui(http, "POST", "/api/nhan-vien/ban-giao-cod/" + phieuMoi, cacPhien["nv2"], new { SoTienBanGiao = khoan.SoTienDaThu + lech, DaNhanTien = true }, null));
            BaoDam(ketQua.Select(p => p.GetInt32()).Order().SequenceEqual(new[] { 204, 409 }), "Bàn giao đồng thời chỉ được ghi một lần.");
            BaoDam((await Doc(http, phieuMoi, ql)).KetQuaDoiSoat == (lech == 0 ? "DU_TIEN" : "THUA_TIEN"), "Phải ghi nhận đủ hoặc thừa tiền đúng thực tế.");
        }
        duLieu.Don.Sql("UPDATE dbo.NHAN_VIEN SET trang_thai=N'INACTIVE' WHERE tai_khoan_id=@id", ("@id", nv.MaTaiKhoan));
        await Gui(http, "GET", doc, nv, null, 403);
        duLieu.Don.Sql("UPDATE dbo.NHAN_VIEN SET trang_thai=N'ACTIVE' WHERE tai_khoan_id=@id", ("@id", nv.MaTaiKhoan));
    }

    /// <summary>Đọc chi tiết qua API và chuyển về DTO để đối chiếu.</summary>
    internal static async Task<PhanHoiKhoanCOD> Doc(HttpClient http, int maPhieu, PhanHoiDangNhap phien)
    {
        var duLieu = await Gui(http, "GET", "/api/doi-soat-cod/" + maPhieu, phien);
        return duLieu.Deserialize<PhanHoiKhoanCOD>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    /// <summary>Gửi HTTP độc lập; khi mã mong đợi null thì trả mã để kiểm tra cạnh tranh.</summary>
    internal static async Task<JsonElement> Gui(HttpClient http, string phuongThuc, string duongDan, PhanHoiDangNhap? phien,
        object? duLieu = null, int? mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null) yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        using var phanHoi = await http.SendAsync(yeuCau);
        Interlocked.Increment(ref soYeuCau);
        int ma = (int)phanHoi.StatusCode;
        if (!mongDoi.HasValue) return JsonSerializer.SerializeToElement(ma);
        BaoDam(ma == mongDoi, $"{phuongThuc} {duongDan}: cần {mongDoi}, nhận {ma}. " + (ma >= 400 ? await phanHoi.Content.ReadAsStringAsync() : ""));
        if (ma != 200) return default;
        return await phanHoi.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Chạy riêng bộ kiểm tra giao diện với API và fixture đang sống.</summary>
    private static async Task KiemTraGiaoDienAsync(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu, int maPhieu, bool desktop)
    {
        ProcessStartInfo thongTin = new(desktop ? "dotnet" : "node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(desktop ? Path.GetFullPath("FrontEnd/Desktop/obj/ChayKiemThuUC10/LoViSong.Desktop.dll")
            : "FrontEnd/Web/KiemThu/UC10_DoiSoatCOD/KiemTraDoiSoatCOD.cjs");
        if (desktop) thongTin.ArgumentList.Add("--kiem-tra-doi-soat");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString().TrimEnd('/');
        thongTin.Environment["LOVISONG_TEN_NV"] = duLieu.Don.TienTo + "nv";
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.Don.MatKhau;
        thongTin.Environment["LOVISONG_MA_PHIEU"] = maPhieu.ToString();
        thongTin.Environment["LOVISONG_PHIEN_ADMIN"] = JsonSerializer.Serialize(cacPhien["ql"]);
        using Process tienTrinh = Process.Start(thongTin)!;
        Task<string> ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
        Task<string> loi = tienTrinh.StandardError.ReadToEndAsync();
        await tienTrinh.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra giao diện UC-10 không đạt.");
    }

    /// <summary>Dừng kiểm tra khi có sai lệch cụ thể.</summary>
    internal static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
