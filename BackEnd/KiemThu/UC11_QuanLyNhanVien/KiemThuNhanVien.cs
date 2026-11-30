using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC09_KetQuaGiaoHang;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoViSong.KiemThu.UC11_QuanLyNhanVien;

/// <summary>Chỉ kiểm tra UC-11 và điểm ảnh hưởng đăng nhập/phân công, dùng fixture tạm.</summary>
internal static class KiemThuNhanVien
{
    private const string DuongDan = "/api/admin/nhan-vien";
    private static readonly JsonSerializerOptions tuyChonJson = new(JsonSerializerDefaults.Web);
    private static int soYeuCau;

    /// <summary>Khởi động API riêng và dọn đúng dữ liệu của lần chạy.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuGiaoHang duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        try
        {
            await mayChu.KhoiDongAsync();
            await duLieu.TaoAsync(mayChu.KhachHttp);
            duLieu.Don.Sql("""
                INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
                VALUES(@ten,@bam,N'ADMIN',N'ACTIVE',SYSUTCDATETIME());
                """, ("@ten", duLieu.Don.TienTo + "admin"),
                ("@bam", new PasswordHasher<object>().HashPassword(new object(), duLieu.Don.MatKhau)));
            PhanHoiDangNhap admin = await DangNhap(mayChu.KhachHttp, duLieu.Don.TienTo + "admin", duLieu.Don.MatKhau);
            if (thamSo.Contains("--desktop"))
            {
                await KiemTraDesktop(mayChu, duLieu, admin);
            }
            else
            {
                await KiemTraApi(mayChu.KhachHttp, duLieu, admin);
                KiemTraRollback(mayChu, duLieu, admin);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-11 và rollback sau ghi nhật ký.");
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
            duLieu.Don.Sql("""
                DELETE FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id IN
                    (SELECT tai_khoan_id FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@admin);
                """, ("@admin", duLieu.Don.TienTo + "admin"));
            duLieu.DonDuLieu();
            duLieu.Don.Sql("""
                DELETE n FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
                    WHERE a.ten_dang_nhap IN (@admin,@nv,@giao,@trung,@rollback,@desktop);
                DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap IN (@admin,@nv,@giao,@trung,@rollback,@desktop);
                """, ("@admin", duLieu.Don.TienTo + "admin"), ("@nv", duLieu.Don.TienTo + "nv"),
                ("@giao", duLieu.Don.TienTo + "giao"), ("@trung", duLieu.Don.TienTo + "trungsdt"),
                ("@rollback", duLieu.Don.TienTo + "rollback"), ("@desktop", duLieu.Don.TienTo + "desktop"));
        }
    }

    /// <summary>Kiểm tra ba luồng UC-11, vai trò chỉ cấp đúng hai loại và lịch sử được giữ.</summary>
    private static async Task KiemTraApi(HttpClient http, DuLieuGiaoHang duLieu, PhanHoiDangNhap admin)
    {
        await Gui(http, "GET", DuongDan, null, null, 401);
        await Gui(http, "GET", DuongDan, duLieu.Don.CacPhien["a"], null, 403);
        await Gui(http, "GET", DuongDan, duLieu.CacPhien["a"], null, 403);
        var trong = await Gui(http, "GET", DuongDan + "?tuKhoa=" + duLieu.Don.TienTo + "chua_co", admin);
        BaoDam(trong.GetArrayLength() == 0, "Không khớp phải trả danh sách trống.");
        await Gui(http, "GET", DuongDan + "?tuKhoa=" + new string('x', 151), admin, null, 400);
        await Gui(http, "GET", DuongDan + "/0", admin, null, 400);
        await Gui(http, "GET", DuongDan + "/2147483647", admin, null, 404);
        var tao = TaoYeuCau(duLieu, "nv");
        await Gui(http, "POST", DuongDan, admin, new { tao.HoTen, tao.TenDangNhap, tao.MatKhau, tao.SoDienThoai, LoaiNhanVien = "ADMIN" }, 400);
        await Gui(http, "POST", DuongDan, admin, new { tao.HoTen, tao.TenDangNhap, tao.SoDienThoai, tao.LoaiNhanVien, MatKhau = "1" }, 400);
        await Gui(http, "POST", DuongDan, admin, new { HoTen = " ", tao.TenDangNhap, tao.MatKhau, tao.SoDienThoai, tao.LoaiNhanVien }, 400);
        var jsonMoi = await Gui(http, "POST", DuongDan, admin, tao);
        BaoDam(!jsonMoi.GetRawText().Contains("matKhau", StringComparison.OrdinalIgnoreCase), "Phản hồi không được có mật khẩu/băm.");
        var nhanVien = jsonMoi.Deserialize<PhanHoiNhanVien>(tuyChonJson)!;
        BaoDam(nhanVien.VaiTro == "NHAN_VIEN" && nhanVien.LoaiNhanVien == "CUA_HANG", "Tạo nhân viên phải khớp vai trò.");
        var phienNV = await DangNhap(http, tao.TenDangNhap, tao.MatKhau);
        await Gui(http, "GET", DuongDan, phienNV, null, 403);
        await Gui(http, "POST", DuongDan, admin, tao, 409);
        var trungSDT = TaoYeuCau(duLieu, "trungsdt");
        trungSDT.SoDienThoai = tao.SoDienThoai;
        await Gui(http, "POST", DuongDan, admin, trungSDT, 409);
        BaoDam((int)duLieu.Don.Sql("SELECT COUNT(*) FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten", ("@ten", trungSDT.TenDangNhap))! == 0,
            "Trùng điện thoại phải rollback tài khoản vừa tạo.");

        var sua = SuaTu(nhanVien);
        sua.HoTen = "Nhân viên cập nhật <b>thử</b>";
        sua.LoaiNhanVien = "GIAO_HANG";
        await Gui(http, "PUT", DuongDan + "/" + nhanVien.MaNhanVien, admin, sua, 204);
        var daSua = await Doc(http, nhanVien.MaNhanVien, admin);
        BaoDam(daSua.VaiTro == "GIAO_HANG" && daSua.LoaiNhanVien == "GIAO_HANG" && daSua.HoTen == sua.HoTen,
            "Sửa loại phải đồng thời sửa quyền đăng nhập.");
        BaoDam((await DangNhap(http, tao.TenDangNhap, tao.MatKhau)).VaiTro == "GIAO_HANG", "Đăng nhập lại phải nhận vai trò mới.");
        await Gui(http, "GET", "/api/doi-soat-cod", phienNV, null, 403);
        sua.TrangThaiTaiKhoan = "LOCKED";
        await Gui(http, "PUT", DuongDan + "/" + nhanVien.MaNhanVien, admin, sua, 204);
        var daKhoa = await Doc(http, nhanVien.MaNhanVien, admin);
        BaoDam(daKhoa.TrangThaiTaiKhoan == "LOCKED" && daKhoa.TrangThaiNhanVien == "INACTIVE", "Khóa phải đồng bộ hai trạng thái.");
        await Gui(http, "POST", "/api/dang-nhap", null, new { tao.TenDangNhap, tao.MatKhau }, 403);
        sua.TrangThaiTaiKhoan = "ACTIVE";
        sua.LoaiNhanVien = "CUA_HANG";
        await Gui(http, "PUT", DuongDan + "/" + nhanVien.MaNhanVien, admin, sua, 204);
        BaoDam((await DangNhap(http, tao.TenDangNhap, tao.MatKhau)).VaiTro == "NHAN_VIEN", "Mở và đổi vai trò ngược phải đăng nhập được.");
        var tim = await Gui(http, "GET", DuongDan + "?tuKhoa=" + tao.TenDangNhap, admin);
        BaoDam(tim.GetArrayLength() == 1, "Tìm tên đăng nhập phải trả đúng hồ sơ.");
        var taoGiao = TaoYeuCau(duLieu, "giao");
        taoGiao.LoaiNhanVien = "GIAO_HANG";
        var nguoiGiao = (await Gui(http, "POST", DuongDan, admin, taoGiao)).Deserialize<PhanHoiNhanVien>(tuyChonJson)!;
        BaoDam((await DangNhap(http, taoGiao.TenDangNhap, taoGiao.MatKhau)).VaiTro == "GIAO_HANG", "Tạo người giao phải đăng nhập đúng vai trò.");
        var suaSai = SuaTu(nguoiGiao);
        suaSai.SoDienThoai = tao.SoDienThoai;
        await Gui(http, "PUT", DuongDan + "/" + nguoiGiao.MaNhanVien, admin, suaSai, 409);
        BaoDam((await Doc(http, nguoiGiao.MaNhanVien, admin)).SoDienThoai == nguoiGiao.SoDienThoai, "Lỗi trùng phải giữ hồ sơ cũ.");
        suaSai.SoDienThoai = nguoiGiao.SoDienThoai;
        suaSai.LoaiNhanVien = "ADMIN";
        await Gui(http, "PUT", DuongDan + "/" + nguoiGiao.MaNhanVien, admin, suaSai, 400);

        var (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        int maGiao = duLieu.CacNguoiGiao["a"];
        var dangGiao = await Doc(http, maGiao, admin);
        var khoaGiao = SuaTu(dangGiao);
        khoaGiao.TrangThaiTaiKhoan = "LOCKED";
        await Gui(http, "PUT", DuongDan + "/" + maGiao, admin, khoaGiao, 409);
        khoaGiao.TrangThaiTaiKhoan = "ACTIVE";
        khoaGiao.LoaiNhanVien = "CUA_HANG";
        await Gui(http, "PUT", DuongDan + "/" + maGiao, admin, khoaGiao, 409);
        await Gui(http, "POST", $"/api/nguoi-giao-hang/lan-giao/{maLan}/thanh-cong", duLieu.CacPhien["a"],
            new { SoTienThu = don.TongCOD, DaGiaoVaThuTien = true }, 204);
        string lichSuTruoc = duLieu.DauVet();
        khoaGiao.LoaiNhanVien = "GIAO_HANG";
        khoaGiao.TrangThaiTaiKhoan = "LOCKED";
        await Gui(http, "PUT", DuongDan + "/" + maGiao, admin, khoaGiao, 204);
        await Gui(http, "GET", "/api/nguoi-giao-hang/lan-giao", duLieu.CacPhien["a"], null, 403);
        khoaGiao.TrangThaiTaiKhoan = "ACTIVE";
        khoaGiao.LoaiNhanVien = "CUA_HANG";
        await Gui(http, "PUT", DuongDan + "/" + maGiao, admin, khoaGiao, 204);
        BaoDam(lichSuTruoc == duLieu.DauVet(), "Khóa/đổi vai trò phải giữ lịch sử đơn, lần giao, phiếu thu và tồn.");
        string nhatKy = (string)duLieu.Don.Sql("SELECT noi_dung_thay_doi FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id=@admin ORDER BY nhat_ky_id DESC",
            ("@admin", admin.MaTaiKhoan))!;
        BaoDam(!nhatKy.Contains("MatKhau", StringComparison.OrdinalIgnoreCase) && nhatKy.Contains("Truoc") && nhatKy.Contains("Sau"), "Nhật ký trước/sau không được chứa mật khẩu.");
        duLieu.Don.Sql("UPDATE dbo.TAI_KHOAN SET trang_thai=N'LOCKED' WHERE tai_khoan_id=@ma", ("@ma", admin.MaTaiKhoan));
        await Gui(http, "GET", DuongDan, admin, null, 403);
        duLieu.Don.Sql("UPDATE dbo.TAI_KHOAN SET trang_thai=N'ACTIVE' WHERE tai_khoan_id=@ma", ("@ma", admin.MaTaiKhoan));
    }

    /// <summary>Chèn lỗi sau INSERT nhật ký thật để chứng minh tạo/sửa đều nguyên tử.</summary>
    private static void KiemTraRollback(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu, PhanHoiDangNhap admin)
    {
        ServiceCollection dichVu = new();
        dichVu.AddLogging();
        dichVu.AddDatabaseServices(mayChu.CauHinh);
        dichVu.ThemDichVuDangNhap(mayChu.CauHinh);
        dichVu.ThemDichVuDangKy();
        dichVu.ThemDichVuDoiSoatCOD();
        dichVu.ThemDichVuQuanLyNhanVien();
        dichVu.AddScoped<IKhoNhatKyQuanTri, KhoNhatKyGayLoi>();
        using var nguon = dichVu.BuildServiceProvider();
        using var phamVi = nguon.CreateScope();
        var dichVuNhanVien = phamVi.ServiceProvider.GetRequiredService<DichVuQuanLyNhanVien>();
        var tao = TaoYeuCau(duLieu, "rollback");
        bool daLoi = false;
        try { dichVuNhanVien.TaoMoi(admin.MaTaiKhoan, tao); }
        catch (InvalidOperationException) { daLoi = true; }
        BaoDam(daLoi && (int)duLieu.Don.Sql("SELECT COUNT(*) FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten", ("@ten", tao.TenDangNhap))! == 0,
            "Lỗi nhật ký phải rollback cả tài khoản và hồ sơ mới.");
        var nhanVien = dichVuNhanVien.LayDanhSach(admin.MaTaiKhoan, duLieu.Don.TienTo + "nv").Single();
        var sua = SuaTu(nhanVien);
        sua.HoTen = "Không được lưu";
        sua.LoaiNhanVien = "GIAO_HANG";
        sua.TrangThaiTaiKhoan = "LOCKED";
        int soNhatKy = (int)duLieu.Don.Sql("SELECT COUNT(*) FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id=@admin", ("@admin", admin.MaTaiKhoan))!;
        daLoi = false;
        try { dichVuNhanVien.CapNhat(admin.MaTaiKhoan, nhanVien.MaNhanVien, sua); }
        catch (InvalidOperationException) { daLoi = true; }
        var sau = dichVuNhanVien.XemChiTiet(admin.MaTaiKhoan, nhanVien.MaNhanVien);
        BaoDam(daLoi && JsonSerializer.Serialize(sau) == JsonSerializer.Serialize(nhanVien)
            && (int)duLieu.Don.Sql("SELECT COUNT(*) FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id=@admin", ("@admin", admin.MaTaiKhoan))! == soNhatKy,
            "Lỗi nhật ký phải rollback hồ sơ, vai trò, trạng thái và nhật ký.");
    }

    /// <summary>Chuẩn bị dữ liệu hợp lệ với tên/điện thoại riêng của fixture.</summary>
    private static YeuCauTaoNhanVien TaoYeuCau(DuLieuGiaoHang duLieu, string hauTo)
    {
        return new YeuCauTaoNhanVien
        {
            HoTen = "Nhân viên thử " + hauTo,
            SoDienThoai = "06" + Random.Shared.NextInt64(10000000, 99999999),
            LoaiNhanVien = "CUA_HANG",
            TenDangNhap = duLieu.Don.TienTo + hauTo,
            MatKhau = duLieu.Don.MatKhau
        };
    }

    /// <summary>Dùng lại các trường hiện tại khi chỉ đổi trạng thái/vai trò.</summary>
    private static YeuCauCapNhatNhanVien SuaTu(PhanHoiNhanVien nhanVien)
    {
        return new YeuCauCapNhatNhanVien
        {
            HoTen = nhanVien.HoTen, SoDienThoai = nhanVien.SoDienThoai,
            LoaiNhanVien = nhanVien.LoaiNhanVien, TrangThaiTaiKhoan = nhanVien.TrangThaiTaiKhoan
        };
    }

    /// <summary>Đọc DTO từ API thật.</summary>
    private static async Task<PhanHoiNhanVien> Doc(HttpClient http, int maNhanVien, PhanHoiDangNhap admin)
    {
        return (await Gui(http, "GET", DuongDan + "/" + maNhanVien, admin)).Deserialize<PhanHoiNhanVien>(tuyChonJson)!;
    }

    /// <summary>Đăng nhập thật để xác minh mật khẩu và quyền sau thay đổi.</summary>
    private static async Task<PhanHoiDangNhap> DangNhap(HttpClient http, string tenDangNhap, string matKhau)
    {
        return (await Gui(http, "POST", "/api/dang-nhap", null, new { TenDangNhap = tenDangNhap, MatKhau = matKhau }))
            .Deserialize<PhanHoiDangNhap>(tuyChonJson)!;
    }

    /// <summary>Gửi HTTP theo token riêng, không in mật khẩu/token khi lỗi.</summary>
    private static async Task<JsonElement> Gui(HttpClient http, string phuongThuc, string duongDan,
        PhanHoiDangNhap? phien, object? duLieu = null, int mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null) yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        using var phanHoi = await http.SendAsync(yeuCau);
        soYeuCau++;
        BaoDam((int)phanHoi.StatusCode == mongDoi, $"{phuongThuc} {duongDan}: cần {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        if (mongDoi != 200) return default;
        return await phanHoi.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Chạy riêng kiểm tra Windows Forms bằng fixture hiện tại.</summary>
    private static async Task KiemTraDesktop(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu, PhanHoiDangNhap admin)
    {
        ProcessStartInfo thongTin = new("dotnet")
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(Path.GetFullPath("FrontEnd/Desktop/obj/KiemTraUC11/LoViSong.Desktop.dll"));
        thongTin.ArgumentList.Add("--kiem-tra-nhan-vien");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_PHIEN_ADMIN"] = JsonSerializer.Serialize(admin);
        thongTin.Environment["LOVISONG_TEN_THU"] = duLieu.Don.TienTo + "desktop";
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.Don.MatKhau;
        using var tienTrinh = Process.Start(thongTin)!;
        var ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
        var loi = tienTrinh.StandardError.ReadToEndAsync();
        await tienTrinh.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra Windows Forms UC-11 không đạt.");
    }

    /// <summary>Dừng đúng trường hợp phát hiện sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
