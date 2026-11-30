using System.Data;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.KhachHang.UC07_GioHang;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC04_XemBanh;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using LoViSong.API.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC07_GioHang;

/// <summary>Chỉ kiểm tra giỏ thật và phần nối từ UC-04 bằng dữ liệu tạm của lần chạy.</summary>
internal static class KiemThuGioHang
{
    private const string DuongDan = "/api/khach-hang/gio-hang";
    private static readonly string tienTo = "gh_" + Guid.NewGuid().ToString("N")[..16];
    private static readonly string matKhauThu = "GioHang@" + Guid.NewGuid().ToString("N");
    private static string chuoiKetNoi = string.Empty;
    private static int soTruongHopDat;

    /// <summary>Mở API riêng, tạo bánh/khách tạm và luôn dọn đúng dữ liệu đã tạo.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        if (thamSo.Contains("--domain"))
        {
            return KiemThuHuongDoiTuong.Chay();
        }

        using MayChuApiKiemThu mayChu = new();
        chuoiKetNoi = mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!;
        DuLieuKiemThuBanh banh = new(chuoiKetNoi);
        try
        {
            await mayChu.KhoiDongAsync();
            banh.TaoDuLieu();
            PhanHoiDangNhap phienMot = await TaoKhachAsync(mayChu.KhachHttp, "a");
            PhanHoiDangNhap phienHai = await TaoKhachAsync(mayChu.KhachHttp, "b");
            if (thamSo.Contains("--web"))
            {
                await KiemTraWebAsync(mayChu.DiaChiApi, banh);
            }
            else
            {
                await KiemTraVaiTroAsync(mayChu);
                await KiemTraApiAsync(mayChu.KhachHttp, banh, phienMot, phienHai);
                Console.WriteLine($"ĐẠT: {soTruongHopDat} yêu cầu API giỏ hàng.");
            }

            BaoDam(banh.TonKhongThayDoi(), "Thao tác giỏ không được thay đổi tồn hoặc thời điểm tồn.");
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            return 1;
        }
        finally
        {
            DonKhachThu();
            banh.DonDuLieu();
        }
    }

    /// <summary>Dùng đăng ký/đăng nhập làm dữ liệu chuẩn bị, không chạy lại bộ kiểm tra của hai UC đó.</summary>
    private static async Task<PhanHoiDangNhap> TaoKhachAsync(HttpClient khach, string hauTo)
    {
        string ten = tienTo + hauTo;
        using HttpResponseMessage dangKy = await khach.PostAsJsonAsync("/api/dang-ky", new
        {
            TenDangNhap = ten, MatKhau = matKhauThu, XacNhanMatKhau = matKhauThu,
            HoTen = "Khách thử giỏ " + hauTo,
            SoDienThoai = "09" + Random.Shared.NextInt64(10000000, 99999999)
        });
        BaoDam((int)dangKy.StatusCode == 201, "Không chuẩn bị được khách thử.");
        using HttpResponseMessage dangNhap = await khach.PostAsJsonAsync("/api/dang-nhap", new
        {
            TenDangNhap = ten, MatKhau = matKhauThu
        });
        BaoDam(dangNhap.IsSuccessStatusCode, "Không mở được phiên khách thử.");
        return (await dangNhap.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!;
    }

    /// <summary>Kiểm tra chủ giỏ, giá thật, cộng dồn, rollback khi quá tồn, cạnh tranh và xóa bánh ngừng bán.</summary>
    private static async Task KiemTraApiAsync(HttpClient khach, DuLieuKiemThuBanh banh,
        PhanHoiDangNhap mot, PhanHoiDangNhap hai)
    {
        int ma = banh.CacMaBanh["conHang"];
        await GuiAsync(khach, null, "GET", "", null, 401);
        PhanHoiGioHang trong = (await GuiAsync(khach, mot, "GET"))!;
        BaoDam(trong.CacMuc.Count == 0 && DemGio(mot.MaTaiKhoan) == 0,
            "Xem giỏ trống không được tạo bản ghi.");
        await GuiAsync(khach, hai, "POST", "/muc", new { MaBanh = ma, SoLuong = 6 }, 409);
        BaoDam(DemGio(hai.MaTaiKhoan) == 0, "Lần thêm đầu thất bại không được để lại giỏ rỗng.");

        PhanHoiGioHang daThem = (await GuiAsync(khach, mot, "POST", "/muc", new
        {
            MaBanh = ma, SoLuong = 2, DonGia = 1, MaKhachHang = hai.MaTaiKhoan
        }))!;
        BaoDam(daThem.TongSoLuong == 2 && daThem.TongTienTamTinh == 790246.90m
            && daThem.CacMuc.Single().TenBanh == banh.TenBanhConHang
            && daThem.CacMuc.Single().DonGiaTamTinh == 395123.45m,
            "Giá, tên, chủ giỏ và tổng phải lấy từ dữ liệu thật.");
        BaoDam((await GuiAsync(khach, hai, "GET"))!.CacMuc.Count == 0, "Không được đọc giỏ khách khác.");
        await GuiAsync(khach, hai, "PUT", "/muc/" + ma, new { SoLuong = 1 }, 404);
        await GuiAsync(khach, hai, "DELETE", "/muc/" + ma, null, 404);

        BaoDam((await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = ma, SoLuong = 1 }))!
            .TongSoLuong == 3, "Thêm lặp phải cộng số lượng.");
        await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = ma, SoLuong = 3 }, 409);
        foreach (int soLuong in new[] { 0, -1 })
        {
            await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = ma, SoLuong = soLuong }, 400);
            await GuiAsync(khach, mot, "PUT", "/muc/" + ma, new { SoLuong = soLuong }, 400);
        }

        await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = ma, SoLuong = 1.5 }, 400);
        await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = 0, SoLuong = 1 }, 400);
        await GuiAsync(khach, mot, "PUT", "/muc/0", new { SoLuong = 1 }, 400);
        await GuiAsync(khach, mot, "DELETE", "/muc/-1", null, 400);
        await GuiAsync(khach, mot, "PUT", "/muc/" + ma, new { SoLuong = 6 }, 409);
        BaoDam((await GuiAsync(khach, mot, "GET"))!.TongSoLuong == 3,
            "Thao tác không hợp lệ phải giữ nguyên giỏ.");
        BaoDam((await GuiAsync(khach, mot, "PUT", "/muc/" + ma, new { SoLuong = 1 }))!.TongSoLuong == 1,
            "Phải lưu được số lượng hợp lệ mới.");

        foreach (string loai in new[] { "hetLuong", "hetTrangThai", "tamNgung", "danhMucNgung", "chuaCoTon" })
        {
            await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = banh.CacMaBanh[loai], SoLuong = 1 }, 409);
        }

        await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = int.MaxValue, SoLuong = 1 }, 409);
        await Task.WhenAll(
            GuiAsync(khach, hai, "POST", "/muc", new { MaBanh = ma, SoLuong = 1 }),
            GuiAsync(khach, hai, "POST", "/muc", new { MaBanh = ma, SoLuong = 1 }));
        BaoDam((await GuiAsync(khach, hai, "GET"))!.TongSoLuong == 2 && DemGio(hai.MaTaiKhoan) == 1,
            "Hai yêu cầu đồng thời phải tạo một giỏ và cộng đủ số lượng.");

        banh.DoiTrangThaiBanh("conHang", "TAM_NGUNG");
        PhanHoiMucGioHang ngungBan = (await GuiAsync(khach, mot, "GET"))!.CacMuc.Single();
        BaoDam(!ngungBan.ConKhaDung && ngungBan.CanhBao is not null && ngungBan.SoLuong == 1,
            "Xem bánh ngừng bán phải giữ mục và cảnh báo, không âm thầm xóa.");
        await GuiAsync(khach, mot, "PUT", "/muc/" + ma, new { SoLuong = 1 }, 409);
        BaoDam((await GuiAsync(khach, mot, "DELETE", "/muc/" + ma))!.CacMuc.Count == 0,
            "Bánh ngừng bán vẫn phải xóa được khỏi giỏ.");
        await GuiAsync(khach, mot, "DELETE", "/muc/" + ma, null, 404);
        banh.DoiTrangThaiBanh("conHang", "DANG_BAN");

        DoiTrangThaiKhach(mot.MaTaiKhoan, "BLOCKED");
        await GuiAsync(khach, mot, "GET", "", null, 403);
        await GuiAsync(khach, mot, "POST", "/muc", new { MaBanh = ma, SoLuong = 1 }, 403);
        DoiTrangThaiKhach(mot.MaTaiKhoan, "NORMAL");
    }

    /// <summary>Tạo JWT kiểm tra có chữ ký đúng để xác nhận cả ba vai trò khác bị chặn tại API giỏ.</summary>
    private static async Task KiemTraVaiTroAsync(MayChuApiKiemThu mayChu)
    {
        CauHinhDangNhap cauHinh = CauHinhDangNhap.DocTu(mayChu.CauHinh);
        foreach (string vaiTro in new[] { "NHAN_VIEN", "GIAO_HANG", "ADMIN" })
        {
            JwtSecurityToken token = new(cauHinh.NoiPhatHanh, cauHinh.NoiSuDung,
                [new Claim("sub", "1"), new Claim("role", vaiTro)],
                DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddMinutes(1),
                new SigningCredentials(cauHinh.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));
            PhanHoiDangNhap phienThu = new() { MaTruyCap = new JwtSecurityTokenHandler().WriteToken(token) };
            await GuiAsync(mayChu.KhachHttp, phienThu, "GET", "", null, 403);
        }
    }

    /// <summary>Gửi một yêu cầu với JWT riêng; không ghi token hoặc nội dung bí mật ra log.</summary>
    private static async Task<PhanHoiGioHang?> GuiAsync(HttpClient khach, PhanHoiDangNhap? phien,
        string phuongThuc, string duongDan = "", object? duLieu = null, int mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), DuongDan + duongDan);
        if (phien is not null)
        {
            yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        }

        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }

        using HttpResponseMessage phanHoi = await khach.SendAsync(yeuCau);
        BaoDam((int)phanHoi.StatusCode == mongDoi,
            $"{phuongThuc} {duongDan}: mong đợi {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        Interlocked.Increment(ref soTruongHopDat);
        if (mongDoi != 200)
        {
            return null;
        }

        BaoDam(phanHoi.Headers.CacheControl?.NoStore == true, "Giỏ riêng không được cache.");
        return await phanHoi.Content.ReadFromJsonAsync<PhanHoiGioHang>();
    }

    /// <summary>Đếm giỏ đúng khách thử để phát hiện GET tự tạo hoặc cạnh tranh tạo trùng.</summary>
    private static int DemGio(int maTaiKhoan)
    {
        using SqlConnection ketNoi = new(chuoiKetNoi);
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT COUNT(*) FROM dbo.GIO_HANG g JOIN dbo.KHACH_HANG k ON k.khach_hang_id = g.khach_hang_id
            WHERE k.tai_khoan_id = @tai_khoan;
            """, ketNoi);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        return (int)lenh.ExecuteScalar()!;
    }

    /// <summary>Chỉ đổi trạng thái hồ sơ của tài khoản tạm do lần chạy tạo.</summary>
    private static void DoiTrangThaiKhach(int maTaiKhoan, string trangThai)
    {
        using SqlConnection ketNoi = new(chuoiKetNoi);
        ketNoi.Open();
        using SqlCommand lenh = new("""
            UPDATE k SET trang_thai = @trang_thai FROM dbo.KHACH_HANG k
            JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
            WHERE t.tai_khoan_id = @tai_khoan AND t.ten_dang_nhap IN (@mot, @hai);
            """, ketNoi);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        ThemTenThu(lenh);
        lenh.ExecuteNonQuery();
    }

    /// <summary>Dọn mục giỏ trước giỏ và hồ sơ; không thao tác tài khoản có sẵn của người dùng.</summary>
    private static void DonKhachThu()
    {
        using SqlConnection ketNoi = new(chuoiKetNoi);
        ketNoi.Open();
        using SqlCommand lenh = new("""
            DECLARE @khach TABLE (id INT);
            INSERT INTO @khach SELECT k.khach_hang_id FROM dbo.KHACH_HANG k
            JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id WHERE t.ten_dang_nhap IN (@mot, @hai);
            DELETE m FROM dbo.MUC_GIO_HANG m JOIN dbo.GIO_HANG g ON g.gio_hang_id = m.gio_hang_id
            WHERE g.khach_hang_id IN (SELECT id FROM @khach);
            DELETE FROM dbo.GIO_HANG WHERE khach_hang_id IN (SELECT id FROM @khach);
            DELETE FROM dbo.KHACH_HANG WHERE khach_hang_id IN (SELECT id FROM @khach);
            DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap IN (@mot, @hai);
            """, ketNoi);
        ThemTenThu(lenh);
        lenh.ExecuteNonQuery();
    }

    /// <summary>Tham số hóa hai tên ngẫu nhiên, không ghép tên vào câu lệnh SQL.</summary>
    private static void ThemTenThu(SqlCommand lenh)
    {
        lenh.Parameters.Add("@mot", SqlDbType.NVarChar, 50).Value = tienTo + "a";
        lenh.Parameters.Add("@hai", SqlDbType.NVarChar, 50).Value = tienTo + "b";
    }

    /// <summary>Chạy riêng giao diện giỏ với API và hai khách tạm của lần kiểm tra.</summary>
    private static async Task KiemTraWebAsync(Uri api, DuLieuKiemThuBanh banh)
    {
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC07_GioHang/KiemTraGioHang.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = api.ToString();
        thongTin.Environment["LOVISONG_KIEM_THU_CAC_BANH"] = JsonSerializer.Serialize(banh.CacMaBanh);
        thongTin.Environment["LOVISONG_KHACH_THU"] = tienTo;
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = matKhauThu;
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web giỏ hàng không đạt.");
    }

    /// <summary>Dừng ở điều kiện thất bại với thông báo không chứa dữ liệu bí mật.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
