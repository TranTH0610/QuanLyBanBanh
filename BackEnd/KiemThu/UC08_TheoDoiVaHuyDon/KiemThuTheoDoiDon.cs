using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC06_DatBanh;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC08_TheoDoiVaHuyDon;

/// <summary>Kiểm tra riêng UC-08 và điểm nối đơn/tồn SQL thật; luôn dọn đúng dữ liệu thử.</summary>
internal static class KiemThuTheoDoiDon
{
    private const string DuongDan = "/api/khach-hang/don-hang";
    private static int soYeuCau;

    /// <summary>Khởi động API cổng riêng và tạo hai khách/bánh tạm.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuDatBanh duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        try
        {
            await mayChu.KhoiDongAsync();
            await duLieu.TaoAsync(mayChu.KhachHttp);
            if (thamSo.Contains("--web"))
            {
                await KiemTraWeb(mayChu, duLieu);
            }
            else
            {
                await KiemTraApi(mayChu, duLieu);
                await KiemTraSequenceVaRollback(mayChu, duLieu);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP chuẩn bị/kiểm tra UC-08; sequence và rollback SQL thật.");
            }

            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            return 1;
        }
        finally
        {
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Kiểm tra quyền, snapshot, trạng thái, hủy lặp/đồng thời và lỗi hoàn tồn.</summary>
    private static async Task KiemTraApi(MayChuApiKiemThu mayChu, DuLieuDatBanh duLieu)
    {
        HttpClient http = mayChu.KhachHttp;
        string a = duLieu.CacPhien["a"].MaTruyCap;
        string b = duLieu.CacPhien["b"].MaTruyCap;
        await Gui<JsonElement>(http, "GET", DuongDan, null, null, 401);
        CauHinhDangNhap cauHinh = CauHinhDangNhap.DocTu(mayChu.CauHinh);
        foreach (string vaiTro in new[] { "ADMIN", "NHAN_VIEN", "GIAO_HANG" })
        {
            JwtSecurityToken token = new(cauHinh.NoiPhatHanh, cauHinh.NoiSuDung,
                new[] { new Claim("sub", "1"), new Claim("role", vaiTro) }, DateTime.UtcNow.AddSeconds(-1),
                DateTime.UtcNow.AddMinutes(1), new SigningCredentials(cauHinh.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));
            await Gui<JsonElement>(http, "GET", DuongDan, new JwtSecurityTokenHandler().WriteToken(token), null, 403);
        }

        List<PhanHoiTomTatDon> rong = (await Gui<List<PhanHoiTomTatDon>>(http, "GET", DuongDan, a))!;
        BaoDam(rong.Count == 0, "Khách mới phải có danh sách trống.");
        PhanHoiDonDaDat don = await TaoDon(http, duLieu);
        string truocDoc = duLieu.DauVet();
        var danhSach = (await Gui<List<PhanHoiTomTatDon>>(http, "GET", DuongDan, a))!;
        BaoDam(danhSach.Count == 1 && danhSach[0].MaDon == don.MaDon && danhSach[0].TongCOD == don.TongCOD,
            "Danh sách phải đúng chủ và tổng tiền đã chốt.");
        BaoDam((await Gui<List<PhanHoiTomTatDon>>(http, "GET", DuongDan, b))!.Count == 0, "Không lộ đơn khách khác.");
        await Gui<JsonElement>(http, "GET", DuongDan + "/" + don.MaDon, b, null, 404);
        await Gui<JsonElement>(http, "POST", DuongDan + "/" + don.MaDon + "/huy", b, new { LyDo = "Thử sai chủ" }, 404);
        await Gui<JsonElement>(http, "GET", DuongDan + "/KHONG_TON_TAI", a, null, 404);
        PhanHoiTheoDoiDon chiTiet = (await Gui<PhanHoiTheoDoiDon>(http, "GET", DuongDan + "/" + don.MaDon, a))!;
        BaoDam(chiTiet.LichSu.Count == 1 && chiTiet.DonHang.CacMuc.Count == 2 && truocDoc == duLieu.DauVet(),
            "Xem đơn phải đủ snapshot/lịch sử và không sửa dữ liệu.");
        duLieu.Sql("UPDATE dbo.BANH SET ten_banh=ten_banh+N'_doi',don_gia_hien_hanh=999 WHERE banh_id=@banh",
            ("@banh", duLieu.Banh.CacMaBanh["conHang"]));
        chiTiet = (await Gui<PhanHoiTheoDoiDon>(http, "GET", DuongDan + "/" + don.MaDon, a))!;
        BaoDam(chiTiet.DonHang.CacMuc[0].TenBanh == don.CacMuc[0].TenBanh
            && chiTiet.DonHang.CacMuc[0].DonGia == don.CacMuc[0].DonGia, "Không thay snapshot khi sản phẩm đổi.");
        await Gui<JsonElement>(http, "POST", DuongDan + "/" + don.MaDon + "/huy", a, new { LyDo = " " }, 400);
        await Gui<JsonElement>(http, "POST", DuongDan + "/" + don.MaDon + "/huy", a, new { LyDo = new string('x', 256) }, 400);

        Task<int> huyMot = HuyLayMa(http, a, don.MaDon);
        Task<int> huyHai = HuyLayMa(http, a, don.MaDon);
        int[] ketQua = await Task.WhenAll(huyMot, huyHai);
        BaoDam(ketQua.Order().SequenceEqual(new[] { 204, 409 }), "Hai lệnh hủy chỉ một lệnh được hoàn tồn.");
        BaoDam((int)duLieu.Sql("SELECT so_luong_dang_giu FROM dbo.TON_BANH WHERE banh_id=@banh",
            ("@banh", duLieu.Banh.CacMaBanh["conHang"]))! == 3, "Hoàn đúng lượng giữ, không hoàn hai lần.");
        BaoDam((int)duLieu.Sql("SELECT so_luong_hien_co FROM dbo.TON_BANH WHERE banh_id=@banh",
            ("@banh", duLieu.Banh.CacMaBanh["conHang"]))! == 8, "Hủy không tăng tồn vật lý.");
        chiTiet = (await Gui<PhanHoiTheoDoiDon>(http, "GET", DuongDan + "/" + don.MaDon, a))!;
        BaoDam(chiTiet.DonHang.TrangThaiDon == "DA_HUY" && chiTiet.LichSu.Count == 2, "Hủy chỉ ghi một lịch sử.");
        BaoDam((int)duLieu.Sql("SELECT nguoi_thuc_hien_fk FROM dbo.LICH_SU_DON WHERE don_hang_id=@don AND trang_thai_den=N'DA_HUY'",
            ("@don", don.MaDonHang))! == duLieu.CacPhien["a"].MaTaiKhoan, "Lịch sử hủy phải ghi tài khoản khách.");

        duLieu.LamSachTinhHuong();
        don = await TaoDon(http, duLieu);
        foreach (string trangThai in new[] { "DA_XAC_NHAN", "DANG_LAM", "DANG_GIAO", "GIAO_THAT_BAI", "HOAN_THANH", "TU_CHOI", "DA_HUY" })
        {
            duLieu.Sql("UPDATE dbo.DON_HANG SET trang_thai_don=@tt WHERE don_hang_id=@don", ("@tt", trangThai), ("@don", don.MaDonHang));
            string truoc = duLieu.DauVet();
            await Gui<JsonElement>(http, "POST", DuongDan + "/" + don.MaDon + "/huy", a, new { LyDo = "Thử trạng thái" }, 409);
            BaoDam(truoc == duLieu.DauVet(), "Đơn không chờ phải giữ nguyên đơn/tồn.");
        }

        duLieu.Sql("UPDATE dbo.DON_HANG SET trang_thai_don=N'CHO_XAC_NHAN' WHERE don_hang_id=@don; UPDATE dbo.TON_BANH SET so_luong_dang_giu=0 WHERE banh_id=@banh;",
            ("@don", don.MaDonHang), ("@banh", duLieu.Banh.CacMaBanh["anhHong"]));
        string truocLoi = duLieu.DauVet();
        await Gui<JsonElement>(http, "POST", DuongDan + "/" + don.MaDon + "/huy", a, new { LyDo = "Thử lỗi hoàn" }, 409);
        BaoDam(truocLoi == duLieu.DauVet(), "Lỗi hoàn bánh thứ hai phải rollback cả hủy và bánh đầu.");
    }

    /// <summary>Quan sát lời gọi thực và chèn lỗi sau ghi lịch sử trên cùng transaction SQL.</summary>
    private static async Task KiemTraSequenceVaRollback(MayChuApiKiemThu mayChu, DuLieuDatBanh duLieu)
    {
        duLieu.LamSachTinhHuong();
        PhanHoiDonDaDat don = await TaoDon(mayChu.KhachHttp, duLieu);
        ServiceCollection dichVu = new();
        dichVu.AddLogging();
        dichVu.AddDatabaseServices(mayChu.CauHinh);
        dichVu.ThemDichVuDangNhap(mayChu.CauHinh);
        dichVu.ThemDichVuDangKy();
        dichVu.ThemDichVuXemBanh();
        dichVu.ThemDichVuGioHang();
        dichVu.ThemDichVuDatBanh(mayChu.CauHinh);
        dichVu.ThemDichVuTheoDoiVaHuyDon();
        dichVu.AddScoped<KhoHuyDonTheoDoi>();
        dichVu.AddScoped<IKhoDonHang>(nguon => nguon.GetRequiredService<KhoHuyDonTheoDoi>());
        dichVu.AddScoped<IKhoChiTietDon>(nguon => nguon.GetRequiredService<KhoHuyDonTheoDoi>());
        dichVu.AddScoped<IKhoTonBanh>(nguon => nguon.GetRequiredService<KhoHuyDonTheoDoi>());
        dichVu.AddScoped<IKhoLichSuDon>(nguon => nguon.GetRequiredService<KhoHuyDonTheoDoi>());
        using ServiceProvider nguon = dichVu.BuildServiceProvider();
        // Nhân viên xác nhận sau lúc khách đọc CHO_XAC_NHAN nhưng trước câu UPDATE hủy.
        using (IServiceScope phamVi = nguon.CreateScope())
        {
            var kho = phamVi.ServiceProvider.GetRequiredService<KhoHuyDonTheoDoi>();
            kho.TruocKhiHuy = () => duLieu.Sql(
                "UPDATE dbo.DON_HANG SET trang_thai_don=N'DA_XAC_NHAN' WHERE don_hang_id=@don",
                ("@don", don.MaDonHang));
            bool daTuChoi = false;
            try
            {
                phamVi.ServiceProvider.GetRequiredService<DichVuTheoDoiVaHuyDon>()
                    .HuyDon(duLieu.CacPhien["a"].MaTaiKhoan, don.MaDon, "Thử cạnh tranh nhân viên");
            }
            catch (InvalidOperationException)
            {
                daTuChoi = true;
            }

            BaoDam(daTuChoi && !kho.CacLoiGoi.Contains("HoanSoLuong") && !kho.CacLoiGoi.Contains("GhiLichSu"),
                "Nhân viên xác nhận trước lúc ghi thì khách không được hủy/hoàn tồn.");
        }

        duLieu.Sql("UPDATE dbo.DON_HANG SET trang_thai_don=N'CHO_XAC_NHAN' WHERE don_hang_id=@don", ("@don", don.MaDonHang));
        string truoc = duLieu.DauVet();
        using (IServiceScope phamVi = nguon.CreateScope())
        {
            var dichVuDon = phamVi.ServiceProvider.GetRequiredService<DichVuTheoDoiVaHuyDon>();
            var kho = phamVi.ServiceProvider.GetRequiredService<KhoHuyDonTheoDoi>();
            dichVuDon.XemChiTiet(duLieu.CacPhien["a"].MaTaiKhoan, don.MaDon);
            BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimDon", "DocLichSu", "DocChiTiet" }), "UC-08.1 phải tìm đúng chủ trước đọc lịch sử.");
            kho.CacLoiGoi.Clear();
            kho.GayLoiLichSu = true;
            bool daLoi = false;
            try
            {
                dichVuDon.HuyDon(duLieu.CacPhien["a"].MaTaiKhoan, don.MaDon, "Thử rollback");
            }
            catch (InvalidOperationException)
            {
                daLoi = true;
            }

            BaoDam(daLoi && truoc == duLieu.DauVet(), "Lỗi lịch sử phải rollback đơn và toàn bộ tồn.");
            BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimDon", "DocChiTiet", "HuyDon", "HoanSoLuong", "HoanSoLuong", "GhiLichSu" }),
                "UC-08.2 phải giữ đúng thứ tự tìm, chi tiết, hủy, hoàn tất cả, lịch sử.");
        }

        BaoDam((int)duLieu.Sql("SELECT COUNT(*) FROM dbo.LICH_SU_DON WHERE don_hang_id=@don", ("@don", don.MaDonHang))! == 1,
            "Lịch sử lỗi vừa ghi cũng phải rollback.");
        await Gui<JsonElement>(mayChu.KhachHttp, "POST", DuongDan + "/" + don.MaDon + "/huy",
            duLieu.CacPhien["a"].MaTruyCap, new { LyDo = "Hủy sau rollback" }, 204);
    }

    /// <summary>Tạo đơn hai bánh qua API thật để kiểm tra nối UC-06 → UC-08.</summary>
    private static async Task<PhanHoiDonDaDat> TaoDon(HttpClient http, DuLieuDatBanh duLieu)
    {
        string phien = duLieu.CacPhien["a"].MaTruyCap;
        foreach (string ten in new[] { "conHang", "anhHong" })
        {
            await Gui<JsonElement>(http, "POST", "/api/khach-hang/gio-hang/muc", phien,
                new { MaBanh = duLieu.Banh.CacMaBanh[ten], SoLuong = 1 });
        }

        var xem = (await Gui<PhanHoiXemTruocDatBanh>(http, "GET", "/api/khach-hang/dat-banh/xem-truoc", phien))!;
        return (await Gui<PhanHoiDonDaDat>(http, "POST", "/api/khach-hang/dat-banh", phien, new
        {
            xem.MaXacNhan,
            NguoiNhan = "Người nhận <b>thử</b>",
            SoDienThoaiNhan = "0900000000",
            DiaChiDayDu = "Địa chỉ snapshot",
            GhiChu = "Giữ nguyên ghi chú lúc đặt"
        }, 201))!;
    }

    /// <summary>Gửi hủy đồng thời, lấy mã phản hồi mà không giả định bên nào thắng.</summary>
    private static async Task<int> HuyLayMa(HttpClient http, string phien, string maDon)
    {
        using HttpRequestMessage yeuCau = new(HttpMethod.Post, DuongDan + "/" + maDon + "/huy");
        yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien);
        yeuCau.Content = JsonContent.Create(new { LyDo = "Khách yêu cầu hủy" });
        using var phanHoi = await http.SendAsync(yeuCau);
        Interlocked.Increment(ref soYeuCau);
        return (int)phanHoi.StatusCode;
    }

    /// <summary>Gửi HTTP có kiểm tra mã; không in mật khẩu/token hoặc body lỗi nội bộ.</summary>
    private static async Task<T?> Gui<T>(HttpClient http, string phuongThuc, string duongDan,
        string? phien, object? duLieu = null, int mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null)
        {
            yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien);
        }

        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }

        using HttpResponseMessage phanHoi = await http.SendAsync(yeuCau);
        soYeuCau++;
        BaoDam((int)phanHoi.StatusCode == mongDoi, $"{phuongThuc} {duongDan}: mong {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        if (mongDoi >= 400 || mongDoi == 204)
        {
            return default;
        }

        return await phanHoi.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>Chạy trình duyệt với tài khoản tạm, giữ bí mật trong biến môi trường của tiến trình con.</summary>
    private static async Task KiemTraWeb(MayChuApiKiemThu mayChu, DuLieuDatBanh duLieu)
    {
        PhanHoiDonDaDat don = await TaoDon(mayChu.KhachHttp, duLieu);
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC08_TheoDoiVaHuyDon/KiemTraTheoDoiDon.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_KHACH_THU"] = duLieu.TienTo;
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.MatKhau;
        thongTin.Environment["LOVISONG_MA_DON"] = don.MaDon;
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web UC-08 không đạt.");
    }

    /// <summary>Dừng tại điều kiện sai và chỉ báo thông tin kiểm tra.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
