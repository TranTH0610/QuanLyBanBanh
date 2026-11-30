using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.Admin.UC15_QuanLyBanh;
using LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC11_QuanLyNhanVien;
using LoViSong.KiemThu.UC13_QuanLyDonHang;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoViSong.KiemThu.UC15_QuanLyBanh;

/// <summary>Chỉ kiểm tra UC-15 và các điểm giá/trạng thái/tồn liên quan trực tiếp.</summary>
internal static class KiemThuQuanLyBanh
{
    private const string DuongDan = "/api/quan-ly-banh";
    private static int soYeuCau;

    /// <summary>Dùng API cổng riêng và dữ liệu tạm; dọn nhật ký trước các fixture theo FK.</summary>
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
                DECLARE @ma INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
                VALUES(@ma,@ten,N'ADMIN',@sdt,N'ACTIVE');
                """, ("@ten", don.TienTo + "admin"), ("@sdt", "08" + Random.Shared.NextInt64(10000000, 99999999)),
                ("@bam", new PasswordHasher<object>().HashPassword(new object(), don.MatKhau)));
            var admin = (await Gui(mayChu.KhachHttp, "POST", "/api/dang-nhap", null,
                new { TenDangNhap = don.TienTo + "admin", don.MatKhau })).Deserialize<PhanHoiDangNhap>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            if (thamSo.Contains("--tra-cuu"))
            {
                int maNgung = don.Banh.CacMaBanh["tamNgung"];
                var ngung = (await Gui(mayChu.KhachHttp, "GET", DuongDan + "?maBanh=" + maNgung, admin)).GetProperty("cacBanh")[0];
                int danhMuc = ngung.GetProperty("maDanhMuc").GetInt32();
                var loc = await Gui(mayChu.KhachHttp, "GET", DuongDan + "?maBanh=" + maNgung + "&maDanhMuc=" + danhMuc, duLieu.CacNhanVien["nv1"]);
                BaoDam(loc.GetProperty("cacBanh").GetArrayLength() == 1
                    && loc.GetProperty("cacBanh")[0].GetProperty("canhBao").GetString()!.Contains("ngừng bán"),
                    "Lọc danh mục phải giữ cảnh báo của bánh ngừng bán.");
                var danhMucNgung = await Gui(mayChu.KhachHttp, "GET", DuongDan + "?maBanh=" + don.Banh.CacMaBanh["danhMucNgung"], admin);
                BaoDam(danhMucNgung.GetProperty("cacBanh")[0].GetProperty("canhBao").GetString()!.Contains("Danh mục"), "Danh mục ngừng không được hiện còn bán được.");
                Console.WriteLine("ĐẠT: kiểm tra riêng cảnh báo bánh ngừng bán khi lọc danh mục và danh mục ngừng sử dụng.");
            }
            else if (thamSo.Contains("--web") || thamSo.Contains("--desktop"))
            {
                await KiemTraGiaoDien(mayChu, duLieu, admin, thamSo.Contains("--web"));
            }
            else
            {
                await KiemTraApi(mayChu, duLieu, admin);
                KiemTraRollback(mayChu, duLieu, admin);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-15, hai điểm rollback và điểm tích hợp giá/trạng thái/tồn.");
            }
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT UC-15: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            Console.Error.WriteLine(loi.StackTrace);
            return 1;
        }
        finally
        {
            don.Sql("""
                DELETE FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id IN
                    (SELECT tai_khoan_id FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten);
                DELETE FROM dbo.NHAT_KY_TON WHERE created_by_fk IN
                    (SELECT n.nhan_vien_id FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id WHERE a.ten_dang_nhap=@ten);
                DELETE n FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id WHERE a.ten_dang_nhap=@ten;
                DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten;
                """, ("@ten", don.TienTo + "admin"));
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Kiểm tra quyền, thêm/sửa/ngừng/mở, dữ liệu sai, tồn đủ lượng giữ và snapshot đơn.</summary>
    private static async Task KiemTraApi(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu, PhanHoiDangNhap admin)
    {
        var http = mayChu.KhachHttp;
        var don = duLieu.GiaoHang.Don;
        var nv = duLieu.CacNhanVien["nv1"];
        int maBanh = don.Banh.CacMaBanh["conHang"];
        var banh = (await Gui(http, "GET", DuongDan + "?maBanh=" + maBanh, admin)).GetProperty("cacBanh")[0];
        int maDanhMuc = banh.GetProperty("maDanhMuc").GetInt32();
        await Gui(http, "GET", DuongDan, null, mongDoi: 401);
        await Gui(http, "GET", DuongDan, don.CacPhien["a"], mongDoi: 403);
        await Gui(http, "GET", DuongDan, duLieu.GiaoHang.CacPhien["a"], mongDoi: 403);
        await Gui(http, "GET", DuongDan + "?maBanh=0", nv, mongDoi: 400);
        await Gui(http, "GET", DuongDan + "?maBanh=2147483647", nv, mongDoi: 404);
        var moi = ThemMoi(maDanhMuc, don.Banh.TienTo + " UC15 mới");
        await Gui(http, "POST", DuongDan, nv, moi, 403);
        var tao = await Gui(http, "POST", DuongDan, admin, moi);
        int maMoi = tao.GetProperty("maBanh").GetInt32();
        BaoDam((int)don.Sql("SELECT COUNT(*) FROM dbo.NHAT_KY_TON WHERE banh_id=@ma AND so_luong_thay_doi=0", ("@ma", maMoi))! == 1,
            "Khởi tạo 0 phải có tồn và nhật ký theo quyết định đã duyệt.");
        await Gui(http, "POST", DuongDan, admin, moi, 409);
        moi.TenBanh += " kiểm tra lỗi";
        moi.DonGia = 0;
        await Gui(http, "POST", DuongDan, admin, moi, 400);
        moi.DonGia = 1000.001m;
        await Gui(http, "POST", DuongDan, admin, moi, 400);
        moi.DonGia = 12500.50m;
        moi.MaDanhMuc = int.MaxValue;
        await Gui(http, "POST", DuongDan, admin, moi, 400);
        moi.MaDanhMuc = maDanhMuc;
        moi.SoLuongBanDau = -1;
        await Gui(http, "POST", DuongDan, admin, moi, 400);
        moi.SoLuongBanDau = 0;
        await Gui(http, "POST", $"{DuongDan}/{maMoi}/dieu-chinh-ton", nv, new { SoLuongThayDoi = 2, LyDo = "Nhập" }, 403);
        await Gui(http, "POST", $"{DuongDan}/{maMoi}/dieu-chinh-ton", admin, new { SoLuongThayDoi = 2, LyDo = " " }, 400);
        await Gui(http, "POST", $"{DuongDan}/{maMoi}/dieu-chinh-ton", admin, new { SoLuongThayDoi = 0, LyDo = "Không đổi" }, 400);
        await Gui(http, "POST", $"{DuongDan}/{maMoi}/dieu-chinh-ton", admin, new { SoLuongThayDoi = 5, LyDo = "Nhập thêm" }, 204);
        await Gui(http, "POST", $"{DuongDan}/{maMoi}/dieu-chinh-ton", admin, new { SoLuongThayDoi = -6, LyDo = "Giảm quá mức" }, 409);
        await Gui(http, "POST", $"{DuongDan}/{maMoi}/dieu-chinh-ton", admin, new { SoLuongThayDoi = int.MaxValue, LyDo = "Vượt INT" }, 409);
        // Sửa giá/tên của bánh đã có đơn phải không đổi bất kỳ snapshot hay tồn nào.
        await duLieu.TaoDonAsync(http);
        string truoc = don.DauVet();
        moi.TenBanh = don.Banh.TienTo + " Bánh đã đổi <b>tên</b>";
        moi.TrangThaiBan = "TAM_NGUNG";
        await Gui(http, "PUT", DuongDan + "/" + maBanh, admin, moi, 204);
        BaoDam(truoc == don.DauVet(), "Sửa bánh không được đổi đơn/giỏ/tồn cũ.");
        await Gui(http, "GET", "/api/banh/" + maBanh, null, mongDoi: 404);
        var ngung = (await Gui(http, "GET", DuongDan + "?maBanh=" + maBanh, nv)).GetProperty("cacBanh")[0];
        BaoDam(ngung.GetProperty("canhBao").GetString()!.Contains("ngừng"), "Nhân viên phải được cảnh báo bánh ngừng bán.");
        int dangGiu = ngung.GetProperty("soLuongDangGiu").GetInt32();
        int hienCo = ngung.GetProperty("soLuongHienCo").GetInt32();
        await Gui(http, "POST", $"{DuongDan}/{maBanh}/dieu-chinh-ton", admin,
            new { SoLuongThayDoi = -(hienCo - dangGiu + 1), LyDo = "Giảm thiếu lượng giữ" }, 409);
        moi.TrangThaiBan = "DANG_BAN";
        await Gui(http, "PUT", DuongDan + "/" + maBanh, admin, moi, 204);
        var congKhai = await Gui(http, "GET", "/api/banh/" + maBanh, null);
        BaoDam(congKhai.GetProperty("donGiaHienHanh").GetDecimal() == moi.DonGia, "Mở lại phải công khai giá hiện hành mới.");
        var loc = await Gui(http, "GET", DuongDan + "?maBanh=" + maBanh + "&maDanhMuc=" + maDanhMuc, nv);
        BaoDam(loc.GetProperty("cacBanh").GetArrayLength() == 1, "Lọc danh mục phải dùng đúng mã bánh.");
        var thieuTon = await Gui(http, "GET", DuongDan + "?maBanh=" + don.Banh.CacMaBanh["chuaCoTon"], nv);
        BaoDam(thieuTon.GetProperty("cacBanh")[0].GetProperty("soLuongKhaDung").ValueKind == JsonValueKind.Null, "Thiếu tồn không được suy diễn bằng 0.");
        BaoDam((await Gui(http, "GET", DuongDan + "?tuKhoa=khong-khop-" + don.TienTo, nv)).GetProperty("cacBanh").GetArrayLength() == 0,
            "Không khớp phải hiện danh sách trống.");
    }

    /// <summary>Tạo yêu cầu hợp lệ mặc định với tồn ban đầu bằng 0.</summary>
    private static YeuCauThemBanh ThemMoi(int maDanhMuc, string ten)
    {
        return new YeuCauThemBanh { MaDanhMuc = maDanhMuc, TenBanh = ten, DonGia = 12500.50m, SoLuongBanDau = 0 };
    }

    /// <summary>Chèn lỗi sau nhật ký tồn và quản trị; so dấu vết bánh/tồn/nhật ký để chứng minh rollback.</summary>
    private static void KiemTraRollback(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu, PhanHoiDangNhap admin)
    {
        var don = duLieu.GiaoHang.Don;
        int ma = don.Banh.CacMaBanh["conHang"];
        int danhMuc = (int)don.Sql("SELECT danh_muc_id FROM dbo.BANH WHERE banh_id=@ma", ("@ma", ma))!;
        for (int loaiLoi = 0; loaiLoi < 2; loaiLoi++)
        {
            ServiceCollection dichVu = new();
            dichVu.AddLogging();
            dichVu.AddDatabaseServices(mayChu.CauHinh);
            dichVu.ThemDichVuDangNhap(mayChu.CauHinh);
            dichVu.ThemDichVuDangKy();
            dichVu.ThemDichVuXemBanh();
            dichVu.ThemDichVuDoiSoatCOD();
            dichVu.ThemDichVuQuanLyDon();
            dichVu.ThemDichVuQuanLyBanh();
            if (loaiLoi == 0) dichVu.AddScoped<IKhoNhatKyTon, KhoNhatKyTonGayLoi>();
            else dichVu.AddScoped<IKhoNhatKyQuanTri, KhoNhatKyGayLoi>();
            using var nguon = dichVu.BuildServiceProvider();
            using var phamVi = nguon.CreateScope();
            var xuLy = phamVi.ServiceProvider.GetRequiredService<DichVuQuanLyBanh>();
            string truoc = DauVet(duLieu, ma);
            bool daLoi = false;
            try
            {
                if (loaiLoi == 0) xuLy.ThemBanh(admin.MaTaiKhoan, ThemMoi(danhMuc, don.Banh.TienTo + " Rollback"));
                else xuLy.DieuChinh(admin.MaTaiKhoan, ma, new YeuCauDieuChinhTon { SoLuongThayDoi = 1, LyDo = "Thử rollback" });
            }
            catch (InvalidOperationException loi)
            {
                daLoi = loi.Message.StartsWith("Lỗi");
            }
            BaoDam(daLoi && truoc == DauVet(duLieu, ma), "Ghi lỗi phải rollback bánh, tồn và cả hai nhật ký.");
        }
    }

    /// <summary>Chụp dữ liệu liên quan đúng tiền tố lần thử, không đọc dữ liệu bí mật.</summary>
    private static string DauVet(DuLieuQuanLyDon duLieu, int ma)
    {
        return (string)duLieu.GiaoHang.Don.Sql("""
            SELECT (SELECT b.* FROM dbo.BANH b WHERE LEFT(b.ten_banh,LEN(@tu))=@tu ORDER BY b.banh_id FOR JSON PATH) AS banh,
                (SELECT * FROM dbo.TON_BANH WHERE banh_id=@ma FOR JSON PATH) AS ton,
                (SELECT j.* FROM dbo.NHAT_KY_TON j JOIN dbo.BANH b ON b.banh_id=j.banh_id WHERE LEFT(b.ten_banh,LEN(@tu))=@tu ORDER BY j.nhat_ky_ton_id FOR JSON PATH) AS lichSu,
                (SELECT j.* FROM dbo.NHAT_KY_QUAN_TRI j JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=j.tai_khoan_admin_id WHERE a.ten_dang_nhap=@admin ORDER BY j.nhat_ky_id FOR JSON PATH) AS quanTri
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER;
            """, ("@ma", ma), ("@tu", duLieu.GiaoHang.Don.Banh.TienTo), ("@admin", duLieu.GiaoHang.Don.TienTo + "admin"))!;
    }

    /// <summary>Gửi yêu cầu riêng; không in phản hồi đăng nhập hoặc token.</summary>
    private static async Task<JsonElement> Gui(HttpClient http, string phuongThuc, string duongDan,
        PhanHoiDangNhap? phien, object? duLieu = null, int mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null) yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        using var phanHoi = await http.SendAsync(yeuCau);
        soYeuCau++;
        BaoDam((int)phanHoi.StatusCode == mongDoi, $"{phuongThuc} {duongDan}: cần {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        return mongDoi == 200 ? await phanHoi.Content.ReadFromJsonAsync<JsonElement>() : default;
    }

    /// <summary>Chạy đúng giao diện UC-15 bằng API/dữ liệu tạm, truyền phiên qua bộ nhớ tiến trình.</summary>
    private static async Task KiemTraGiaoDien(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu, PhanHoiDangNhap admin, bool web)
    {
        ProcessStartInfo thongTin = new(web ? "node" : "dotnet")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(web ? "FrontEnd/Web/KiemThu/UC15_QuanLyBanh/KiemTraTon.cjs"
            : "FrontEnd/Desktop/obj/KiemThuUC15/LoViSong.Desktop.dll");
        if (!web) thongTin.ArgumentList.Add("--kiem-tra-banh");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_TEN_NV"] = duLieu.GiaoHang.Don.TienTo + "nv1";
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.GiaoHang.Don.MatKhau;
        thongTin.Environment["LOVISONG_MA_BANH"] = duLieu.GiaoHang.Don.Banh.CacMaBanh["conHang"].ToString();
        thongTin.Environment["LOVISONG_TIEN_TO"] = duLieu.GiaoHang.Don.Banh.TienTo;
        thongTin.Environment["LOVISONG_PHIEN_ADMIN"] = JsonSerializer.Serialize(admin);
        using var tienTrinh = Process.Start(thongTin)!;
        var ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
        var loi = tienTrinh.StandardError.ReadToEndAsync();
        await tienTrinh.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra giao diện UC-15 không đạt.");
    }

    /// <summary>Dừng tại đúng trường hợp phát hiện sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
