using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.Admin.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Requests.Admin.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC11_QuanLyNhanVien;
using LoViSong.KiemThu.UC13_QuanLyDonHang;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoViSong.KiemThu.UC14_QuanLyKhachHang;

/// <summary>Chỉ kiểm tra UC-14 và đăng nhập/trạng thái dùng chung bị ảnh hưởng.</summary>
internal static class KiemThuQuanLyKhachHang
{
    private const string DuongDan = "/api/quan-ly-khach-hang";
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);
    private static int soYeuCau;

    /// <summary>Dùng API cổng riêng và dữ liệu tạm, luôn dọn đúng dữ liệu lần chạy.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuQuanLyDon duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        var don = duLieu.GiaoHang.Don;
        try
        {
            await mayChu.KhoiDongAsync();
            await duLieu.TaoAsync(mayChu.KhachHttp);
            don.Sql("""
                INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
                VALUES(@ten,@bam,N'ADMIN',N'ACTIVE',SYSUTCDATETIME());
                """, ("@ten", don.TienTo + "admin"),
                ("@bam", new PasswordHasher<object>().HashPassword(new object(), don.MatKhau)));
            var admin = (await Gui(mayChu.KhachHttp, "POST", "/api/dang-nhap", null,
                new { TenDangNhap = don.TienTo + "admin", don.MatKhau })).Deserialize<PhanHoiDangNhap>(json)!;
            int maKhach = (int)don.Sql("SELECT khach_hang_id FROM dbo.KHACH_HANG WHERE tai_khoan_id=@ma", ("@ma", don.CacPhien["a"].MaTaiKhoan))!;
            await duLieu.TaoDonAsync(mayChu.KhachHttp);
            // Chuỗi HTML trong tên phải hiển thị như văn bản trên cả hai giao diện.
            don.Sql("UPDATE dbo.KHACH_HANG SET ho_ten=@ten WHERE khach_hang_id=@ma", ("@ten", "Khách UC14 <b>thử</b>"), ("@ma", maKhach));
            if (thamSo.Contains("--web") || thamSo.Contains("--desktop"))
            {
                await KiemTraGiaoDien(mayChu, duLieu, admin, maKhach, thamSo.Contains("--web"));
            }
            else
            {
                await KiemTraApi(mayChu, duLieu, admin, maKhach);
                KiemTraRollback(mayChu, duLieu, admin, maKhach);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-14 và rollback SQL thật.");
            }
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT UC-14: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            Console.Error.WriteLine(loi.StackTrace);
            return 1;
        }
        finally
        {
            don.Sql("""
                DELETE FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id IN
                    (SELECT tai_khoan_id FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten);
                DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten;
                """, ("@ten", don.TienTo + "admin"));
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Kiểm tra quyền, tìm/hồ sơ, khóa/mở, lý do, cạnh tranh và giữ nguyên đơn/liên hệ.</summary>
    private static async Task KiemTraApi(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu, PhanHoiDangNhap admin, int maKhach)
    {
        var http = mayChu.KhachHttp;
        var don = duLieu.GiaoHang.Don;
        var nv = duLieu.CacNhanVien["nv1"];
        await Gui(http, "GET", DuongDan, null, mongDoi: 401);
        await Gui(http, "GET", DuongDan, don.CacPhien["a"], mongDoi: 403);
        await Gui(http, "GET", DuongDan, duLieu.GiaoHang.CacPhien["a"], mongDoi: 403);
        await Gui(http, "GET", DuongDan + "/0", nv, mongDoi: 400);
        await Gui(http, "GET", DuongDan + "/2147483647", nv, mongDoi: 404);
        await Gui(http, "GET", DuongDan + "?tuKhoa=" + new string('a', 151), nv, mongDoi: 400);
        BaoDam((await Gui(http, "GET", DuongDan + "?tuKhoa=" + don.TienTo, nv)).GetArrayLength() == 0, "Không khớp phải trả danh sách trống.");
        foreach (string tuKhoa in new[] { "Khách UC14", "KH" + maKhach, maKhach.ToString() })
        {
            var ketQua = await Gui(http, "GET", DuongDan + "?tuKhoa=" + Uri.EscapeDataString(tuKhoa), nv);
            BaoDam(ketQua.EnumerateArray().Any(khach => khach.GetProperty("maKhachHang").GetInt32() == maKhach), "Tìm phải có đúng khách theo tên/mã.");
        }
        var hoSo = (await Gui(http, "GET", DuongDan + "/" + maKhach, admin)).Deserialize<PhanHoiHoSoKhachHang>(json)!;
        BaoDam(hoSo.CacDon.Count == 1 && hoSo.KhachHang.SoDon == 1 && hoSo.KhachHang.Email is null,
            "Hồ sơ phải lấy đúng đơn của khách và cho phép email trống.");
        var dienThoai = await Gui(http, "GET", DuongDan + "?tuKhoa=" + hoSo.KhachHang.SoDienThoai, nv);
        BaoDam(dienThoai.GetArrayLength() == 1, "Tra cứu điện thoại phải chính xác.");
        BaoDam(!(await Gui(http, "GET", DuongDan, nv)).GetRawText().Contains("matKhau", StringComparison.OrdinalIgnoreCase), "Không lộ mật khẩu.");
        string truoc = don.DauVet();
        var khoa = YeuCau(hoSo.KhachHang, true);
        await Gui(http, "PUT", DuongDan + "/" + maKhach + "/trang-thai", nv, khoa, 403);
        khoa.LyDo = " ";
        await Gui(http, "PUT", DuongDan + "/" + maKhach + "/trang-thai", admin, khoa, 400);
        khoa.LyDo = "Lý do khóa thử";
        await Gui(http, "PUT", DuongDan + "/" + maKhach + "/trang-thai", admin, khoa, 204);
        var daKhoa = (await Gui(http, "GET", DuongDan + "/" + maKhach, nv)).Deserialize<PhanHoiHoSoKhachHang>(json)!;
        BaoDam(daKhoa.KhachHang.TrangThaiTaiKhoan == "LOCKED" && daKhoa.KhachHang.TrangThaiHoSo == "BLOCKED"
            && daKhoa.CacDon.Count == 1, "Khóa phải đồng bộ hai trạng thái và vẫn tra cứu được lịch sử.");
        await Gui(http, "POST", "/api/dang-nhap", null, new { TenDangNhap = don.TienTo + "a", don.MatKhau }, 403);
        await Gui(http, "GET", "/api/khach-hang/gio-hang", don.CacPhien["a"], mongDoi: 404);
        await Gui(http, "PUT", DuongDan + "/" + maKhach + "/trang-thai", admin, khoa, 409);
        // Trạng thái mong đợi cũ không được ghi đè trạng thái đang khóa.
        await Gui(http, "PUT", DuongDan + "/" + maKhach + "/trang-thai", admin, YeuCau(hoSo.KhachHang, false), 409);
        await Gui(http, "PUT", DuongDan + "/" + maKhach + "/trang-thai", admin, YeuCau(daKhoa.KhachHang, false), 204);
        var daMo = (await Gui(http, "GET", DuongDan + "/" + maKhach, admin)).Deserialize<PhanHoiHoSoKhachHang>(json)!;
        BaoDam(daMo.KhachHang.TrangThaiTaiKhoan == "ACTIVE" && daMo.KhachHang.TrangThaiHoSo == "NORMAL"
            && daMo.KhachHang.HoTen == hoSo.KhachHang.HoTen && daMo.KhachHang.SoDienThoai == hoSo.KhachHang.SoDienThoai
            && truoc == don.DauVet(), "Mở lại không được đổi liên hệ, đơn, giỏ hoặc tồn.");
        await Gui(http, "POST", "/api/dang-nhap", null, new { TenDangNhap = don.TienTo + "a", don.MatKhau });
        BaoDam((int)don.Sql("SELECT COUNT(*) FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id=@ma AND doi_tuong_id=@khach",
            ("@ma", admin.MaTaiKhoan), ("@khach", maKhach))! == 2, "Chỉ ghi hai nhật ký thành công, không ghi các lần lỗi.");
    }

    /// <summary>Tạo yêu cầu dựa vào snapshot trạng thái đã hiển thị.</summary>
    private static YeuCauKhoaMoKhachHang YeuCau(PhanHoiKhachHang khach, bool khoa)
    {
        return new YeuCauKhoaMoKhachHang
        {
            KhoaTaiKhoan = khoa, LyDo = khoa ? "Lý do khóa thử" : "",
            TrangThaiTaiKhoanDaDoc = khach.TrangThaiTaiKhoan, TrangThaiHoSoDaDoc = khach.TrangThaiHoSo
        };
    }

    /// <summary>Gây lỗi sau khi INSERT nhật ký thật; tài khoản, hồ sơ và nhật ký phải cùng rollback.</summary>
    private static void KiemTraRollback(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu, PhanHoiDangNhap admin, int maKhach)
    {
        ServiceCollection dichVu = new();
        dichVu.AddLogging();
        dichVu.AddDatabaseServices(mayChu.CauHinh);
        dichVu.ThemDichVuDangNhap(mayChu.CauHinh);
        dichVu.ThemDichVuDangKy();
        dichVu.ThemDichVuDatBanh(mayChu.CauHinh);
        dichVu.ThemDichVuDoiSoatCOD();
        dichVu.ThemDichVuQuanLyKhachHang();
        dichVu.AddScoped<IKhoNhatKyQuanTri, KhoNhatKyGayLoi>();
        using var nguon = dichVu.BuildServiceProvider();
        using var phamVi = nguon.CreateScope();
        var xuLy = phamVi.ServiceProvider.GetRequiredService<DichVuKhoaMoKhachHang>();
        bool daLoi = false;
        try
        {
            xuLy.DoiTrangThai(admin.MaTaiKhoan, maKhach, YeuCau(new PhanHoiKhachHang
            {
                TrangThaiTaiKhoan = "ACTIVE", TrangThaiHoSo = "NORMAL"
            }, true));
        }
        catch (InvalidOperationException loi)
        {
            daLoi = loi.Message == "Lỗi kiểm tra sau nhật ký.";
        }
        BaoDam(daLoi, "Phải đi đến bước ghi nhật ký trước khi gây lỗi.");
        BaoDam((int)duLieu.GiaoHang.Don.Sql("""
            SELECT COUNT(*) FROM dbo.KHACH_HANG k JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
            WHERE k.khach_hang_id=@ma AND k.trang_thai=N'NORMAL' AND a.trang_thai=N'ACTIVE';
            """, ("@ma", maKhach))! == 1, "Lỗi nhật ký phải rollback cả hai trạng thái.");
        BaoDam((int)duLieu.GiaoHang.Don.Sql("SELECT COUNT(*) FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id=@ma", ("@ma", admin.MaTaiKhoan))! == 2,
            "Nhật ký đã INSERT cũng phải rollback.");
        // Kiểm tra đúng phương thức dùng chung vừa sửa, không chạy lại toàn UC-11.
        using var phamViMoi = nguon.CreateScope();
        var giaoDich = phamViMoi.ServiceProvider.GetRequiredService<IGiaoDichDuLieu>();
        var taiKhoan = phamViMoi.ServiceProvider.GetRequiredService<TaiKhoan>();
        int maNhanVien = duLieu.CacNhanVien["nv1"].MaTaiKhoan;
        giaoDich.ThucHien(() =>
        {
            taiKhoan.TimTheoMa(maNhanVien)!.DoiTrangThai("LOCKED");
            return true;
        });
        BaoDam((string)duLieu.GiaoHang.Don.Sql("SELECT trang_thai FROM dbo.NHAN_VIEN WHERE tai_khoan_id=@ma", ("@ma", maNhanVien))! == "INACTIVE",
            "DoiTrangThai phải giữ đồng bộ nhân viên của UC-11.");
    }

    /// <summary>Gửi HTTP độc lập; không in token hoặc phản hồi đăng nhập.</summary>
    private static async Task<JsonElement> Gui(HttpClient http, string phuongThuc, string duongDan, PhanHoiDangNhap? phien,
        object? duLieu = null, int mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null) yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        using var phanHoi = await http.SendAsync(yeuCau);
        soYeuCau++;
        BaoDam((int)phanHoi.StatusCode == mongDoi, $"{phuongThuc} {duongDan}: cần {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        return mongDoi == 200 ? await phanHoi.Content.ReadFromJsonAsync<JsonElement>() : default;
    }

    /// <summary>Chạy đúng kiểm tra giao diện UC-14 bằng API và dữ liệu tạm của lần chạy.</summary>
    private static async Task KiemTraGiaoDien(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu, PhanHoiDangNhap admin, int maKhach, bool web)
    {
        ProcessStartInfo thongTin = new(web ? "node" : "dotnet")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(web ? "FrontEnd/Web/KiemThu/UC14_QuanLyKhachHang/KiemTraKhachHang.cjs"
            : "FrontEnd/Desktop/obj/KiemThuUC14/LoViSong.Desktop.dll");
        if (!web) thongTin.ArgumentList.Add("--kiem-tra-khach-hang");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_TEN_NV"] = duLieu.GiaoHang.Don.TienTo + "nv1";
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.GiaoHang.Don.MatKhau;
        thongTin.Environment["LOVISONG_MA_KHACH"] = maKhach.ToString();
        thongTin.Environment["LOVISONG_PHIEN_ADMIN"] = JsonSerializer.Serialize(admin);
        using var tienTrinh = Process.Start(thongTin)!;
        var ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
        var loi = tienTrinh.StandardError.ReadToEndAsync();
        await tienTrinh.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra giao diện UC-14 không đạt.");
    }

    /// <summary>Dừng tại đúng trường hợp phát hiện sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
